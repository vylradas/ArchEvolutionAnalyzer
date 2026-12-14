using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using ArchAnalyzer.Core.Models;

namespace ArchAnalyzer.Providers.Roslyn
{
    public class RoslynStructureReader
    {
        public List<TypeStructure> ReadTypes(
            CSharpCompilation compilation,
            IReadOnlyCollection<string> projectFilePaths)
        {
            if (compilation == null)
            {
                throw new ArgumentNullException(nameof(compilation));
            }

            if (projectFilePaths == null)
            {
                throw new ArgumentNullException(nameof(projectFilePaths));
            }

            var internalTypes = GetInternalTypes(compilation);

            var resultBySymbol =
                new Dictionary<INamedTypeSymbol, TypeStructure>(
                    SymbolEqualityComparer.Default);

            foreach (SyntaxTree syntaxTree in compilation.SyntaxTrees)
            {
                SemanticModel semanticModel =
                    compilation.GetSemanticModel(syntaxTree);

                SyntaxNode root = syntaxTree.GetRoot();

                foreach (TypeDeclarationSyntax declaration
                         in root.DescendantNodes().OfType<TypeDeclarationSyntax>())
                {
                    if (declaration is not ClassDeclarationSyntax &&
                        declaration is not InterfaceDeclarationSyntax)
                    {
                        continue;
                    }

                    INamedTypeSymbol? symbol =
                        semanticModel.GetDeclaredSymbol(declaration);

                    if (symbol == null)
                    {
                        continue;
                    }

                    if (!resultBySymbol.TryGetValue(
                            symbol,
                            out TypeStructure? typeStructure))
                    {
                        string namespaceName =
                            symbol.ContainingNamespace.IsGlobalNamespace
                                ? string.Empty
                                : symbol.ContainingNamespace.ToDisplayString();

                        typeStructure = new TypeStructure
                        {
                            Name = symbol.Name,
                            FullName = symbol.ToDisplayString(
                                SymbolDisplayFormat.CSharpErrorMessageFormat),
                            Namespace = namespaceName,
                            ModuleName = ResolveModuleName(
                                syntaxTree.FilePath,
                                projectFilePaths,
                                namespaceName)
                        };

                        resultBySymbol.Add(symbol, typeStructure);
                    }

                    if (!string.IsNullOrWhiteSpace(syntaxTree.FilePath) &&
                        !typeStructure.SourceFiles.Contains(syntaxTree.FilePath))
                    {
                        typeStructure.SourceFiles.Add(syntaxTree.FilePath);
                    }

                    ReadBaseTypes(
                        declaration,
                        semanticModel,
                        symbol,
                        internalTypes,
                        typeStructure);

                    ReadDependencies(
                        declaration,
                        semanticModel,
                        symbol,
                        internalTypes,
                        typeStructure);

                    ReadMethods(declaration, typeStructure);
                }
            }

            return resultBySymbol.Values.ToList();
        }

        private static HashSet<INamedTypeSymbol> GetInternalTypes(
            CSharpCompilation compilation)
        {
            var internalTypes = new HashSet<INamedTypeSymbol>(
                SymbolEqualityComparer.Default);

            foreach (SyntaxTree syntaxTree in compilation.SyntaxTrees)
            {
                SemanticModel semanticModel =
                    compilation.GetSemanticModel(syntaxTree);

                SyntaxNode root = syntaxTree.GetRoot();

                foreach (SyntaxNode node in root.DescendantNodes())
                {
                    INamedTypeSymbol? symbol = null;

                    if (node is BaseTypeDeclarationSyntax typeDeclaration)
                    {
                        symbol = semanticModel.GetDeclaredSymbol(
                            typeDeclaration);
                    }
                    else if (node is DelegateDeclarationSyntax delegateDeclaration)
                    {
                        symbol = semanticModel.GetDeclaredSymbol(
                            delegateDeclaration);
                    }

                    if (symbol != null)
                    {
                        internalTypes.Add(symbol.OriginalDefinition);
                    }
                }
            }

            return internalTypes;
        }

        private static string ResolveModuleName(
            string sourceFilePath,
            IReadOnlyCollection<string> projectFilePaths,
            string namespaceName)
        {
            string normalizedSourcePath =
                NormalizePath(sourceFilePath);

            string? closestProjectPath = null;
            int longestDirectoryLength = -1;

            foreach (string projectFilePath in projectFilePaths)
            {
                string normalizedProjectPath =
                    NormalizePath(projectFilePath);

                string projectDirectory =
                    NormalizePath(
                        Path.GetDirectoryName(normalizedProjectPath)
                        ?? string.Empty);

                bool belongsToProject;

                if (string.IsNullOrEmpty(projectDirectory))
                {
                    belongsToProject = true;
                }
                else
                {
                    belongsToProject =
                        normalizedSourcePath.StartsWith(
                            projectDirectory + "/",
                            StringComparison.OrdinalIgnoreCase);
                }

                if (belongsToProject &&
                    projectDirectory.Length > longestDirectoryLength)
                {
                    closestProjectPath = normalizedProjectPath;
                    longestDirectoryLength = projectDirectory.Length;
                }
            }

            if (closestProjectPath != null)
            {
                return Path.GetFileNameWithoutExtension(
                    closestProjectPath);
            }

            if (!string.IsNullOrWhiteSpace(namespaceName))
            {
                return namespaceName;
            }

            return "Global";
        }

        private static string NormalizePath(string path)
        {
            return path.Replace('\\', '/');
        }

        private static void ReadBaseTypes(
            TypeDeclarationSyntax declaration,
            SemanticModel semanticModel,
            INamedTypeSymbol currentType,
            HashSet<INamedTypeSymbol> internalTypes,
            TypeStructure typeStructure)
        {
            if (declaration.BaseList == null)
            {
                return;
            }

            foreach (BaseTypeSyntax baseType in declaration.BaseList.Types)
            {
                ITypeSymbol? typeSymbol =
                    semanticModel.GetTypeInfo(baseType.Type).Type;

                if (typeSymbol == null)
                {
                    continue;
                }

                string baseTypeName =
                    typeSymbol.ToDisplayString(
                        SymbolDisplayFormat.CSharpErrorMessageFormat);

                if (!typeStructure.BaseTypes.Contains(baseTypeName))
                {
                    typeStructure.BaseTypes.Add(baseTypeName);
                }

                AddInternalTypeDependencies(
                    typeSymbol,
                    currentType,
                    internalTypes,
                    typeStructure);
            }
        }

        private static void ReadDependencies(
            TypeDeclarationSyntax declaration,
            SemanticModel semanticModel,
            INamedTypeSymbol currentType,
            HashSet<INamedTypeSymbol> internalTypes,
            TypeStructure typeStructure)
        {
            IEnumerable<SyntaxNode> nodes =
                declaration.DescendantNodes(
                    node =>
                        node == declaration ||
                        (!(node is TypeDeclarationSyntax) &&
                         !(node is EnumDeclarationSyntax) &&
                         !(node is DelegateDeclarationSyntax)));

            foreach (TypeSyntax typeSyntax in nodes.OfType<TypeSyntax>())
            {
                ITypeSymbol? typeSymbol =
                    semanticModel.GetTypeInfo(typeSyntax).Type;

                AddInternalTypeDependencies(
                    typeSymbol,
                    currentType,
                    internalTypes,
                    typeStructure);
            }

            foreach (VariableDeclaratorSyntax variable in nodes.OfType<VariableDeclaratorSyntax>())
            {
                if (semanticModel.GetDeclaredSymbol(variable) is ILocalSymbol localSymbol)
                {
                    AddInternalTypeDependencies(
                        localSymbol.Type,
                        currentType,
                        internalTypes,
                        typeStructure);
                }
            }

            foreach (ObjectCreationExpressionSyntax objectCreation
                     in nodes.OfType<ObjectCreationExpressionSyntax>())
            {
                ITypeSymbol? typeSymbol =
                    semanticModel.GetTypeInfo(objectCreation).Type;

                AddInternalTypeDependencies(
                    typeSymbol,
                    currentType,
                    internalTypes,
                    typeStructure);
            }

            foreach (ImplicitObjectCreationExpressionSyntax objectCreation
                     in nodes.OfType<ImplicitObjectCreationExpressionSyntax>())
            {
                ITypeSymbol? typeSymbol =
                    semanticModel.GetTypeInfo(objectCreation).Type;

                AddInternalTypeDependencies(
                    typeSymbol,
                    currentType,
                    internalTypes,
                    typeStructure);
            }
        }

        private static void AddInternalTypeDependencies(
            ITypeSymbol? typeSymbol,
            INamedTypeSymbol currentType,
            HashSet<INamedTypeSymbol> internalTypes,
            TypeStructure typeStructure)
        {
            if (typeSymbol == null)
            {
                return;
            }

            if (typeSymbol is IArrayTypeSymbol arrayType)
            {
                AddInternalTypeDependencies(
                    arrayType.ElementType,
                    currentType,
                    internalTypes,
                    typeStructure);

                return;
            }

            if (typeSymbol is IPointerTypeSymbol pointerType)
            {
                AddInternalTypeDependencies(
                    pointerType.PointedAtType,
                    currentType,
                    internalTypes,
                    typeStructure);

                return;
            }

            if (typeSymbol is INamedTypeSymbol namedType)
            {
                INamedTypeSymbol originalType =
                    namedType.OriginalDefinition;

                bool isCurrentType =
                    SymbolEqualityComparer.Default.Equals(
                        originalType,
                        currentType.OriginalDefinition);

                if (!isCurrentType && internalTypes.Contains(originalType))
                {
                    string dependencyName =
                        originalType.ToDisplayString(
                            SymbolDisplayFormat.CSharpErrorMessageFormat);

                    if (!typeStructure.Dependencies.Contains(dependencyName))
                    {
                        typeStructure.Dependencies.Add(dependencyName);
                    }
                }

                foreach (ITypeSymbol typeArgument in namedType.TypeArguments)
                {
                    AddInternalTypeDependencies(
                        typeArgument,
                        currentType,
                        internalTypes,
                        typeStructure);
                }
            }
        }

        private static void ReadMethods(
            TypeDeclarationSyntax declaration,
            TypeStructure typeStructure)
        {
            foreach (MethodDeclarationSyntax method
                     in declaration.Members.OfType<MethodDeclarationSyntax>())
            {
                typeStructure.Methods.Add(new MethodStructure
                {
                    Name = method.Identifier.ValueText,
                    DecisionPoints = CountDecisionPoints(method)
                });
            }
        }

        private static int CountDecisionPoints(
            MethodDeclarationSyntax method)
        {
            IEnumerable<SyntaxNode> nodes =
                method.DescendantNodes(
                    node =>
                        !(node is AnonymousFunctionExpressionSyntax) &&
                        !(node is LocalFunctionStatementSyntax));

            int decisionPoints = 0;

            foreach (SyntaxNode node in nodes)
            {
                if (node is IfStatementSyntax ||
                    node is ForStatementSyntax ||
                    node is ForEachStatementSyntax ||
                    node is ForEachVariableStatementSyntax ||
                    node is WhileStatementSyntax ||
                    node is DoStatementSyntax ||
                    node is CatchClauseSyntax ||
                    node is ConditionalExpressionSyntax ||
                    node is SwitchExpressionArmSyntax)
                {
                    decisionPoints++;
                }
                else if (node is SwitchLabelSyntax switchLabel &&
                         !(switchLabel is DefaultSwitchLabelSyntax))
                {
                    decisionPoints++;
                }
                else if (node is BinaryExpressionSyntax binaryExpression &&
                         (binaryExpression.IsKind(
                              SyntaxKind.LogicalAndExpression) ||
                          binaryExpression.IsKind(
                              SyntaxKind.LogicalOrExpression)))
                {
                    decisionPoints++;
                }
            }

            return decisionPoints;
        }
    }
}
