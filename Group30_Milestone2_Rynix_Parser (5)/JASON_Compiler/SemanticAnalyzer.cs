using System;
using System.Collections.Generic;

namespace JASON_Compiler
{
    public class Symbol
    {
        public string Name;
        public string Kind;          // "var", "val", "param", "fun", "class", "init"
        public string Type;          // "Int", "Float", "String", "Bool", "Char", "Void", "Array<...>", or class name
        public List<string> ParamTypes = new List<string>();
        public Dictionary<string, Symbol> Members = new Dictionary<string, Symbol>();

        public Symbol(string name, string kind, string type)
        {
            Name = name;
            Kind = kind;
            Type = type;
        }
    }

    public class SymbolTable
    {
        private Stack<Dictionary<string, Symbol>> scopes = new Stack<Dictionary<string, Symbol>>();

        public void EnterScope()
        {
            scopes.Push(new Dictionary<string, Symbol>());
        }

        public void ExitScope()
        {
            if (scopes.Count > 0)
                scopes.Pop();
        }

        public bool Add(Symbol sym)
        {
            if (scopes.Count == 0)
                EnterScope();

            var current = scopes.Peek();
            if (current.ContainsKey(sym.Name))
                return false; // Duplicate in same scope

            current[sym.Name] = sym;
            return true;
        }

        public Symbol Lookup(string name)
        {
            foreach (var scope in scopes)
            {
                if (scope.ContainsKey(name))
                    return scope[name];
            }
            return null;
        }

        public Symbol LookupCurrent(string name)
        {
            if (scopes.Count == 0)
                return null;

            var current = scopes.Peek();
            return current.ContainsKey(name) ? current[name] : null;
        }
    }

    public class SemanticAnalyzer
    {
        private SymbolTable table = new SymbolTable();
        private string currentFunctionReturnType = null;
        private Symbol currentClass = null;

        public void StartAnalyzing(Node root)
        {
            if (root == null)
                return;

            table = new SymbolTable();
            currentFunctionReturnType = null;
            currentClass = null;

            table.EnterScope(); // Global scope
            AnalyzeProgram(root);
            table.ExitScope();
        }

        private void AddError(string message)
        {
            Errors.Error_List.Add("Semantic Error: " + message);
        }

        // ==================== Program & Declarations ====================

        private void AnalyzeProgram(Node node)
        {
            if (node == null || node.Children.Count == 0)
                return;

            AnalyzeDeclList(node.Children[0]);
        }

        private void AnalyzeDeclList(Node node)
        {
            while (node != null && node.Children.Count > 0)
            {
                AnalyzeDecl(node.Children[0]);
                node = node.Children.Count > 1 ? node.Children[1] : null;
            }
        }

        private void AnalyzeDecl(Node node)
        {
            if (node == null || node.Children.Count == 0)
                return;

            Node child = node.Children[0];
            if (child == null)
                return;

            if (child.Name == "ClassDecl")
                AnalyzeClassDecl(child);
            else if (child.Name == "FunDecl")
                AnalyzeFunDecl(child, null);
            else if (child.Name == "Statement")
                AnalyzeStatement(child);
        }

        private void AnalyzeClassDecl(Node node)
        {
            if (node == null || node.Children.Count < 4)
                return;

            string className = GetLexeme(node.Children[1]);
            Symbol classSym = new Symbol(className, "class", className);

            if (!table.Add(classSym))
            {
                AddError("Duplicate class declaration '" + className + "'.");
                return;
            }

            currentClass = classSym;
            table.EnterScope();

            Node membersNode = node.Children[3];
            AnalyzeClassMembers(membersNode, classSym);

            table.ExitScope();
            currentClass = null;
        }

        private void AnalyzeClassMembers(Node node, Symbol classSym)
        {
            while (node != null && node.Children.Count > 0)
            {
                Node memberNode = node.Children[0];
                if (memberNode != null && memberNode.Children.Count > 0)
                {
                    Node inner = memberNode.Children[0];
                    if (inner.Name == "VarDecl")
                        AnalyzeVarDecl(inner, classSym);
                    else if (inner.Name == "FunDecl")
                        AnalyzeFunDecl(inner, classSym);
                    else if (inner.Name == "InitDecl")
                        AnalyzeInitDecl(inner, classSym);
                }
                node = node.Children.Count > 1 ? node.Children[1] : null;
            }
        }

        private void AnalyzeInitDecl(Node node, Symbol classSym)
        {
            if (node == null || node.Children.Count < 5)
                return;

            Symbol initSym = new Symbol("init", "init", classSym.Name);
            List<Symbol> parameters = ExtractParams(node.Children[2]);
            foreach (var p in parameters)
                initSym.ParamTypes.Add(p.Type);

            if (classSym.Members.ContainsKey("init"))
                AddError("Duplicate constructor 'init' in class '" + classSym.Name + "'.");
            else
                classSym.Members["init"] = initSym;

            table.EnterScope();
            foreach (var p in parameters)
            {
                if (!table.Add(p))
                    AddError("Duplicate parameter '" + p.Name + "' in init.");
            }

            string prevReturn = currentFunctionReturnType;
            currentFunctionReturnType = "Void";
            AnalyzeBlock(node.Children[4], false);
            currentFunctionReturnType = prevReturn;

            table.ExitScope();
        }

        private void AnalyzeFunDecl(Node node, Symbol classSym)
        {
            if (node == null || node.Children.Count < 8)
                return;

            string funName = GetLexeme(node.Children[1]);
            string returnType = ExtractDatatype(node.Children[6]);
            CheckDatatypeExists(returnType);

            Symbol funSym = new Symbol(funName, "fun", returnType);
            List<Symbol> parameters = ExtractParams(node.Children[3]);
            foreach (var p in parameters)
                funSym.ParamTypes.Add(p.Type);

            if (classSym != null)
            {
                if (classSym.Members.ContainsKey(funName))
                    AddError("Duplicate function '" + funName + "' in class '" + classSym.Name + "'.");
                else
                    classSym.Members[funName] = funSym;
            }
            else
            {
                if (!table.Add(funSym))
                    AddError("Duplicate function declaration '" + funName + "'.");
            }

            table.EnterScope();
            foreach (var p in parameters)
            {
                if (!table.Add(p))
                    AddError("Duplicate parameter '" + p.Name + "' in function '" + funName + "'.");
            }

            string prevReturn = currentFunctionReturnType;
            currentFunctionReturnType = returnType;
            AnalyzeBlock(node.Children[7], false);
            currentFunctionReturnType = prevReturn;

            table.ExitScope();
        }

        private List<Symbol> ExtractParams(Node paramDecls)
        {
            List<Symbol> list = new List<Symbol>();
            if (paramDecls == null || paramDecls.Children.Count == 0)
                return list;

            Node paramsNode = paramDecls.Children[0];
            if (paramsNode == null || paramsNode.Children.Count == 0)
                return list;

            AddParam(paramsNode.Children[0], list);
            Node parDecls = paramsNode.Children.Count > 1 ? paramsNode.Children[1] : null;
            while (parDecls != null && parDecls.Children.Count >= 2)
            {
                AddParam(parDecls.Children[1], list);
                parDecls = parDecls.Children.Count > 2 ? parDecls.Children[2] : null;
            }

            return list;
        }

        private void AddParam(Node paramDecl, List<Symbol> list)
        {
            if (paramDecl == null || paramDecl.Children.Count < 3)
                return;

            string pName = GetLexeme(paramDecl.Children[0]);
            string pType = ExtractDatatype(paramDecl.Children[2]);
            CheckDatatypeExists(pType);
            list.Add(new Symbol(pName, "param", pType));
        }

        // ==================== Statements & Blocks ====================

        private void AnalyzeBlock(Node node, bool createScope)
        {
            if (node == null || node.Children.Count < 2)
                return;

            if (createScope)
                table.EnterScope();

            AnalyzeStatements(node.Children[1]);

            if (createScope)
                table.ExitScope();
        }

        private void AnalyzeStatements(Node node)
        {
            while (node != null && node.Children.Count > 0)
            {
                AnalyzeStatement(node.Children[0]);
                node = node.Children.Count > 1 ? node.Children[1] : null;
            }
        }

        private void AnalyzeStatement(Node node)
        {
            if (node == null || node.Children.Count == 0)
                return;

            Node child = node.Children[0];
            if (child == null)
                return;

            switch (child.Name)
            {
                case "VarDecl":
                    AnalyzeVarDecl(child, null);
                    break;
                case "IfStmt":
                    AnalyzeIfStmt(child);
                    break;
                case "WhileStmt":
                    AnalyzeWhileStmt(child);
                    break;
                case "ForStmt":
                    AnalyzeForStmt(child);
                    break;
                case "ReturnStmt":
                    AnalyzeReturnStmt(child);
                    break;
                case "PrintStmt":
                    AnalyzePrintStmt(child);
                    break;
                case "AssignOrCall":
                    AnalyzeAssignOrCall(child);
                    break;
            }
        }

        private void AnalyzeVarDecl(Node node, Symbol classSym)
        {
            if (node == null || node.Children.Count < 3)
                return;

            string kind = GetLexeme(node.Children[0].Children[0]); // "var" or "val"
            string varName = GetLexeme(node.Children[1]);
            Node varRest = node.Children[2];

            string declaredType = "Unknown";
            string exprType = null;

            if (varRest != null && varRest.Children.Count >= 2)
            {
                if (GetLexeme(varRest.Children[0]) == "=")
                {
                    exprType = AnalyzeExpression(varRest.Children[1]);
                    declaredType = exprType;
                }
                else
                {
                    declaredType = ExtractDatatype(varRest.Children[1]);
                    CheckDatatypeExists(declaredType);

                    if (varRest.Children.Count > 2 && varRest.Children[2] != null)
                    {
                        Node varInit = varRest.Children[2];
                        if (varInit.Children.Count >= 2)
                            exprType = AnalyzeExpression(varInit.Children[1]);
                    }
                }
            }

            if (exprType != null && !IsTypeCompatible(declaredType, exprType))
            {
                AddError("Type mismatch in declaration of '" + varName + "': cannot assign '" + exprType + "' to '" + declaredType + "'.");
            }

            Symbol sym = new Symbol(varName, kind, declaredType);
            if (classSym != null)
            {
                if (classSym.Members.ContainsKey(varName))
                    AddError("Duplicate field '" + varName + "' in class '" + classSym.Name + "'.");
                else
                    classSym.Members[varName] = sym;
            }

            if (!table.Add(sym))
            {
                AddError("Duplicate variable declaration '" + varName + "' in the same scope.");
            }
        }

        private void AnalyzeIfStmt(Node node)
        {
            if (node == null || node.Children.Count < 3)
                return;

            AnalyzeCondition(node.Children[1]);
            AnalyzeBlock(node.Children[2], true);

            if (node.Children.Count > 3 && node.Children[3] != null)
            {
                Node elseClause = node.Children[3];
                if (elseClause.Children.Count > 1)
                    AnalyzeBlock(elseClause.Children[1], true);
            }
        }

        private void AnalyzeWhileStmt(Node node)
        {
            if (node == null || node.Children.Count < 3)
                return;

            AnalyzeCondition(node.Children[1]);
            AnalyzeBlock(node.Children[2], true);
        }

        private void AnalyzeForStmt(Node node)
        {
            if (node == null || node.Children.Count < 6)
                return;

            string loopVar = GetLexeme(node.Children[1]);
            string startType = AnalyzeExpression(node.Children[3]);

            Node rangeClause = node.Children[4];
            string itemType = startType;

            if (rangeClause != null && rangeClause.Children.Count >= 2)
            {
                string endType = AnalyzeExpression(rangeClause.Children[1]);
                if (startType != "Int" || endType != "Int")
                    AddError("Range bounds in 'for' loop must be Int.");
                itemType = "Int";
            }
            else if (startType.StartsWith("Array<") && startType.EndsWith(">"))
            {
                itemType = startType.Substring(6, startType.Length - 7);
            }

            table.EnterScope();
            table.Add(new Symbol(loopVar, "val", itemType));
            AnalyzeBlock(node.Children[5], false);
            table.ExitScope();
        }

        private void AnalyzeReturnStmt(Node node)
        {
            if (node == null || node.Children.Count < 2)
                return;

            string exprType = AnalyzeExpression(node.Children[1]);
            if (currentFunctionReturnType == null)
            {
                AddError("'return' statement used outside of a function.");
            }
            else if (currentFunctionReturnType == "Void")
            {
                AddError("Function with 'Void' return type cannot return a value.");
            }
            else if (!IsTypeCompatible(currentFunctionReturnType, exprType))
            {
                AddError("Return type mismatch: expected '" + currentFunctionReturnType + "', got '" + exprType + "'.");
            }
        }

        private void AnalyzePrintStmt(Node node)
        {
            if (node == null || node.Children.Count < 3)
                return;

            List<string> argTypes = ExtractArgTypes(node.Children[2]);
            foreach (string t in argTypes)
            {
                if (t == "Void")
                    AddError("Cannot print a 'Void' expression.");
            }
        }

        private void AnalyzeAssignOrCall(Node node)
        {
            if (node == null || node.Children.Count < 3)
                return;

            string baseName = GetLexeme(node.Children[0]);
            Symbol sym = table.Lookup(baseName);
            if (sym == null)
            {
                AddError("Undeclared identifier '" + baseName + "'.");
                return;
            }

            bool isAssignable = (sym.Kind == "var" || sym.Kind == "val" || sym.Kind == "param");
            bool lastIsMemberOrIndex;
            string targetType = ResolvePostfix(sym, node.Children[1], out lastIsMemberOrIndex);
            if (lastIsMemberOrIndex)
                isAssignable = true;

            Node assignRest = node.Children[2];
            if (assignRest != null && assignRest.Children.Count >= 2)
            {
                if (!isAssignable)
                {
                    AddError("Cannot assign a value to '" + baseName + "'.");
                }
                else if (sym.Kind == "val" && !lastIsMemberOrIndex)
                {
                    AddError("Cannot reassign immutable 'val' variable '" + baseName + "'.");
                }

                string rhsType = AnalyzeExpression(assignRest.Children[1]);
                if (!IsTypeCompatible(targetType, rhsType))
                {
                    AddError("Assignment type mismatch: cannot assign '" + rhsType + "' to '" + targetType + "'.");
                }
            }
        }

        // ==================== Conditions & Expressions ====================

        private string AnalyzeCondition(Node node)
        {
            if (node == null || node.Children.Count == 0)
                return "Unknown";

            string leftType = AnalyzeExpression(node.Children[0]);
            Node condRest = node.Children.Count > 1 ? node.Children[1] : null;

            if (condRest != null && condRest.Children.Count >= 2)
            {
                string op = GetLexeme(condRest.Children[0].Children[0]);
                string rightType = AnalyzeExpression(condRest.Children[1]);

                if (op == "==" || op == "!=")
                {
                    if (!IsTypeCompatible(leftType, rightType) && !IsTypeCompatible(rightType, leftType))
                        AddError("Cannot compare '" + leftType + "' and '" + rightType + "' with '" + op + "'.");
                }
                else
                {
                    if (!IsNumeric(leftType) || !IsNumeric(rightType))
                        AddError("Relational operator '" + op + "' requires numeric operands, got '" + leftType + "' and '" + rightType + "'.");
                }
                return "Bool";
            }

            if (leftType != "Bool" && leftType != "Unknown")
            {
                AddError("Condition must evaluate to 'Bool', got '" + leftType + "'.");
            }
            return "Bool";
        }

        private string AnalyzeExpression(Node node)
        {
            if (node == null || node.Children.Count == 0)
                return "Unknown";

            string leftType = AnalyzeTerm(node.Children[0]);
            Node expNode = node.Children.Count > 1 ? node.Children[1] : null;

            while (expNode != null && expNode.Children.Count >= 2)
            {
                string op = GetLexeme(expNode.Children[0].Children[0]);
                string rightType = AnalyzeTerm(expNode.Children[1]);
                leftType = CombineBinaryType(op, leftType, rightType);
                expNode = expNode.Children.Count > 2 ? expNode.Children[2] : null;
            }

            return leftType;
        }

        private string AnalyzeTerm(Node node)
        {
            if (node == null || node.Children.Count == 0)
                return "Unknown";

            string leftType = AnalyzeFactor(node.Children[0]);
            Node terNode = node.Children.Count > 1 ? node.Children[1] : null;

            while (terNode != null && terNode.Children.Count >= 2)
            {
                string op = GetLexeme(terNode.Children[0].Children[0]);
                string rightType = AnalyzeFactor(terNode.Children[1]);
                leftType = CombineBinaryType(op, leftType, rightType);
                terNode = terNode.Children.Count > 2 ? terNode.Children[2] : null;
            }

            return leftType;
        }

        private string AnalyzeFactor(Node node)
        {
            if (node == null || node.Children.Count == 0)
                return "Unknown";

            Node first = node.Children[0];
            if (first == null)
                return "Unknown";

            if (first.Name == "Identifier")
            {
                string name = GetLexeme(first);
                Symbol sym = table.Lookup(name);
                if (sym == null)
                {
                    AddError("Undeclared identifier '" + name + "'.");
                    return "Unknown";
                }
                Node postfix = node.Children.Count > 1 ? node.Children[1] : null;
                bool dummy;
                return ResolvePostfix(sym, postfix, out dummy);
            }
            else if (first.Name == "Constant")
            {
                return GetConstantType(first);
            }
            else if (first.Name == "(")
            {
                return AnalyzeCondition(node.Children[1]);
            }
            else if (first.Name == "[")
            {
                List<string> elems = ExtractArgTypes(node.Children[1]);
                if (elems.Count == 0)
                    return "Array<Unknown>";
                return "Array<" + elems[0] + ">";
            }
            else if (first.Name == "new")
            {
                string className = GetLexeme(node.Children[1]);
                Symbol classSym = table.Lookup(className);
                if (classSym == null || classSym.Kind != "class")
                {
                    AddError("Undeclared class '" + className + "'.");
                    return "Unknown";
                }

                List<string> argTypes = ExtractArgTypes(node.Children[3]);
                if (classSym.Members.ContainsKey("init"))
                {
                    CheckCallArguments("init of " + className, classSym.Members["init"].ParamTypes, argTypes);
                }
                else if (argTypes.Count > 0)
                {
                    AddError("Class '" + className + "' has no 'init' constructor accepting arguments.");
                }
                return className;
            }
            else if (first.Name == "input")
            {
                return "Input";
            }
            else if (first.Name == "-" || first.Name == "!")
            {
                string innerType = AnalyzeFactor(node.Children[1]);
                if (first.Name == "-" && !IsNumeric(innerType))
                    AddError("Unary '-' requires numeric operand, got '" + innerType + "'.");
                if (first.Name == "!" && innerType != "Bool" && innerType != "Unknown")
                    AddError("Unary '!' requires 'Bool' operand, got '" + innerType + "'.");
                return innerType;
            }

            return "Unknown";
        }

        private string ResolvePostfix(Symbol baseSym, Node postfix, out bool lastIsMemberOrIndex)
        {
            lastIsMemberOrIndex = false;
            if (baseSym == null)
                return "Unknown";

            string currentType = baseSym.Type;
            Symbol currentSym = baseSym;

            while (postfix != null && postfix.Children.Count > 0)
            {
                string op = postfix.Children[0].Name;
                if (op == ".")
                {
                    string memberName = GetLexeme(postfix.Children[1]);
                    Symbol classSym = table.Lookup(currentType);
                    if (classSym == null || classSym.Kind != "class")
                    {
                        AddError("Type '" + currentType + "' is not a class and has no member '" + memberName + "'.");
                        return "Unknown";
                    }
                    if (!classSym.Members.ContainsKey(memberName))
                    {
                        AddError("Undeclared member '" + memberName + "' in class '" + currentType + "'.");
                        return "Unknown";
                    }
                    currentSym = classSym.Members[memberName];
                    currentType = currentSym.Type;
                    lastIsMemberOrIndex = true;
                    postfix = postfix.Children.Count > 2 ? postfix.Children[2] : null;
                }
                else if (op == "(")
                {
                    List<string> argTypes = ExtractArgTypes(postfix.Children[1]);
                    if (currentSym == null || currentSym.Kind != "fun")
                    {
                        AddError("'" + (currentSym != null ? currentSym.Name : currentType) + "' is not a function.");
                        return "Unknown";
                    }
                    CheckCallArguments(currentSym.Name, currentSym.ParamTypes, argTypes);
                    currentType = currentSym.Type;
                    currentSym = null;
                    lastIsMemberOrIndex = false;
                    postfix = postfix.Children.Count > 3 ? postfix.Children[3] : null;
                }
                else if (op == "[")
                {
                    string indexType = AnalyzeExpression(postfix.Children[1]);
                    if (indexType != "Int" && indexType != "Unknown")
                        AddError("Array index must be 'Int', got '" + indexType + "'.");

                    if (currentType.StartsWith("Array<") && currentType.EndsWith(">"))
                        currentType = currentType.Substring(6, currentType.Length - 7);
                    else if (currentType != "Unknown")
                        AddError("Cannot index non-array type '" + currentType + "'.");

                    currentSym = null;
                    lastIsMemberOrIndex = true;
                    postfix = postfix.Children.Count > 3 ? postfix.Children[3] : null;
                }
                else
                {
                    break;
                }
            }

            return currentType;
        }

        // ==================== Helpers ====================

        private List<string> ExtractArgTypes(Node argListNode)
        {
            List<string> types = new List<string>();
            if (argListNode == null || argListNode.Children.Count == 0)
                return types;

            Node argsNode = argListNode.Children[0];
            if (argsNode == null || argsNode.Children.Count == 0)
                return types;

            types.Add(AnalyzeExpression(argsNode.Children[0]));
            Node argRest = argsNode.Children.Count > 1 ? argsNode.Children[1] : null;
            while (argRest != null && argRest.Children.Count >= 2)
            {
                types.Add(AnalyzeExpression(argRest.Children[1]));
                argRest = argRest.Children.Count > 2 ? argRest.Children[2] : null;
            }

            return types;
        }

        private void CheckCallArguments(string funName, List<string> expected, List<string> actual)
        {
            if (expected.Count != actual.Count)
            {
                AddError("Function '" + funName + "' expects " + expected.Count + " argument(s), got " + actual.Count + ".");
                return;
            }

            for (int i = 0; i < expected.Count; i++)
            {
                if (!IsTypeCompatible(expected[i], actual[i]))
                {
                    AddError("Argument " + (i + 1) + " of '" + funName + "' expects '" + expected[i] + "', got '" + actual[i] + "'.");
                }
            }
        }

        private string CombineBinaryType(string op, string left, string right)
        {
            if (left == "Unknown" || right == "Unknown")
                return "Unknown";

            if (op == "+" && (left == "String" || right == "String"))
            {
                if (left == "String" && right == "String")
                    return "String";
                AddError("Cannot apply '+' to '" + left + "' and '" + right + "'.");
                return "Unknown";
            }

            if (!IsNumeric(left) || !IsNumeric(right))
            {
                AddError("Operator '" + op + "' requires numeric operands, got '" + left + "' and '" + right + "'.");
                return "Unknown";
            }

            return (left == "Float" || right == "Float") ? "Float" : "Int";
        }

        private bool IsNumeric(string type)
        {
            return type == "Int" || type == "Float" || type == "Unknown" || type == "Input";
        }

        private bool IsTypeCompatible(string target, string source)
        {
            if (target == "Unknown" || source == "Unknown" || source == "Input")
                return true;
            if (target == source)
                return true;
            if (target == "Float" && source == "Int")
                return true;
            if (source == "Null" && !IsPrimitive(target))
                return true;
            return false;
        }

        private bool IsPrimitive(string type)
        {
            return type == "Int" || type == "Float" || type == "Bool" || type == "Char" || type == "Void";
        }

        private void CheckDatatypeExists(string type)
        {
            if (type == "Int" || type == "Float" || type == "String" ||
                type == "Bool" || type == "Char" || type == "Void" || type == "Unknown")
                return;

            if (type.StartsWith("Array<") && type.EndsWith(">"))
            {
                CheckDatatypeExists(type.Substring(6, type.Length - 7));
                return;
            }

            Symbol sym = table.Lookup(type);
            if (sym == null || sym.Kind != "class")
            {
                AddError("Undeclared type or class '" + type + "'.");
            }
        }

        private string ExtractDatatype(Node dtNode)
        {
            if (dtNode == null || dtNode.Children.Count == 0)
                return "Unknown";

            if (dtNode.Children.Count == 4 && GetLexeme(dtNode.Children[0]) == "Array")
                return "Array<" + ExtractDatatype(dtNode.Children[2]) + ">";

            return GetLexeme(dtNode.Children[0]);
        }

        private string GetConstantType(Node constNode)
        {
            if (constNode == null || constNode.Children.Count == 0)
                return "Unknown";

            switch (constNode.Children[0].Name)
            {
                case "IntegerLiteral": return "Int";
                case "FloatLiteral": return "Float";
                case "StringLiteral": return "String";
                case "CharacterLiteral": return "Char";
                case "BooleanLiteral": return "Bool";
                case "NullLiteral": return "Null";
                default: return "Unknown";
            }
        }

        private string GetLexeme(Node node)
        {
            if (node == null)
                return "";
            return !string.IsNullOrEmpty(node.Lexeme) ? node.Lexeme : node.Name;
        }
    }
}
