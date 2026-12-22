using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Rynix_Compiler
{
    public class Node
    {
        public List<Node> Children = new List<Node>();

        public string Name;
        public Node(string N)
        {
            this.Name = N;
        }
    }

    public class Parser
    {
        int InputPointer = 0;
        List<Token> TokenStream;
        public Node root;

        public Node StartParsing(List<Token> TokenStream)
        {
            this.InputPointer = 0;
            this.TokenStream = TokenStream;
            root = Program();
            return root;
        }

        bool checkToken(string lex)
        {
            if (InputPointer < TokenStream.Count && TokenStream[InputPointer].lex == lex)
                return true;
            return false;
        }

        bool checkType(Token_Class type)
        {
            if (InputPointer < TokenStream.Count && TokenStream[InputPointer].token_type == type)
                return true;
            return false;
        }

        bool isStmtStart()
        {
            if (checkToken("var") || checkToken("val") || checkToken("if") ||
                checkToken("while") || checkToken("for") || checkToken("return") ||
                checkToken("print") || checkToken("break") || checkToken("continue") ||
                checkType(Token_Class.Identifier))
            {
                return true;
            }
            return false;
        }

        bool isConstant()
        {
            if (checkType(Token_Class.IntegerLiteral) || checkType(Token_Class.FloatLiteral) ||
                checkType(Token_Class.StringLiteral) || checkType(Token_Class.CharacterLiteral) ||
                checkType(Token_Class.BooleanLiteral) || checkType(Token_Class.NullLiteral))
            {
                return true;
            }
            return false;
        }

        bool isExprStart()
        {
            if (checkType(Token_Class.Identifier) || isConstant() ||
                checkToken("(") || checkToken("[") || checkToken("new") ||
                checkToken("input") || checkToken("-") || checkToken("!"))
            {
                return true;
            }
            return false;
        }

        Node Program()
        {
            Node program = new Node("Program");
            program.Children.Add(DeclList());
            return program;
        }

        Node DeclList()
        {
            if (checkToken("class") || checkToken("fun") || isStmtStart())
            {
                Node declList = new Node("DeclList");
                declList.Children.Add(Decl());
                declList.Children.Add(Decls());
                return declList;
            }
            else if (InputPointer < TokenStream.Count)
            {
                Errors.Error_List.Add("Parsing Error: Expected declaration or statement and " + TokenStream[InputPointer].lex + " found");
                InputPointer++;
                return DeclList();
            }
            return null;
        }

        Node Decls()
        {
            if (checkToken("class") || checkToken("fun") || isStmtStart())
            {
                Node decls = new Node("Decls");
                decls.Children.Add(Decl());
                decls.Children.Add(Decls());
                return decls;
            }
            else if (InputPointer < TokenStream.Count)
            {
                Errors.Error_List.Add("Parsing Error: Expected declaration or statement and " + TokenStream[InputPointer].lex + " found");
                InputPointer++;
                return Decls();
            }
            return null;
        }

        Node Decl()
        {
            Node decl = new Node("Decl");
            if (checkToken("class"))
            {
                decl.Children.Add(ClassDecl());
            }
            else if (checkToken("fun"))
            {
                decl.Children.Add(FunDecl());
            }
            else
            {
                decl.Children.Add(Statement());
            }
            return decl;
        }

        Node ClassDecl()
        {
            Node classDecl = new Node("ClassDecl");
            classDecl.Children.Add(match("class"));
            classDecl.Children.Add(match(Token_Class.Identifier));
            classDecl.Children.Add(match("{"));
            classDecl.Children.Add(ClassMembers());
            classDecl.Children.Add(match("}"));
            return classDecl;
        }

        Node ClassMembers()
        {
            if (checkToken("var") || checkToken("val") || checkToken("init") || checkToken("fun"))
            {
                Node members = new Node("ClassMembers");
                members.Children.Add(ClassMember());
                members.Children.Add(CMembers());
                return members;
            }
            else if (InputPointer < TokenStream.Count && !checkToken("}"))
            {
                Errors.Error_List.Add("Parsing Error: Expected class member or } and " + TokenStream[InputPointer].lex + " found");
                InputPointer++;
                return ClassMembers();
            }
            return null;
        }

        Node CMembers()
        {
            if (checkToken("var") || checkToken("val") || checkToken("init") || checkToken("fun"))
            {
                Node cmembers = new Node("CMembers");
                cmembers.Children.Add(ClassMember());
                cmembers.Children.Add(CMembers());
                return cmembers;
            }
            else if (InputPointer < TokenStream.Count && !checkToken("}"))
            {
                Errors.Error_List.Add("Parsing Error: Expected class member or } and " + TokenStream[InputPointer].lex + " found");
                InputPointer++;
                return CMembers();
            }
            return null;
        }

        Node ClassMember()
        {
            Node member = new Node("ClassMember");
            if (checkToken("init"))
            {
                member.Children.Add(InitDecl());
            }
            else if (checkToken("fun"))
            {
                member.Children.Add(FunDecl());
            }
            else
            {
                member.Children.Add(VarDecl());
            }
            return member;
        }

        Node InitDecl()
        {
            Node initDecl = new Node("InitDecl");
            initDecl.Children.Add(match("init"));
            initDecl.Children.Add(match("("));
            initDecl.Children.Add(ParamDecls());
            initDecl.Children.Add(match(")"));
            initDecl.Children.Add(Block());
            return initDecl;
        }

        Node FunDecl()
        {
            Node funDecl = new Node("FunDecl");
            funDecl.Children.Add(match("fun"));
            funDecl.Children.Add(match(Token_Class.Identifier));
            funDecl.Children.Add(match("("));
            funDecl.Children.Add(ParamDecls());
            funDecl.Children.Add(match(")"));
            funDecl.Children.Add(match(":"));
            funDecl.Children.Add(Datatype());
            funDecl.Children.Add(Block());
            return funDecl;
        }

        Node ParamDecls()
        {
            if (checkType(Token_Class.Identifier))
            {
                Node paramDecls = new Node("ParamDecls");
                paramDecls.Children.Add(Params());
                return paramDecls;
            }
            return null;
        }

        Node Params()
        {
            Node p = new Node("Params");
            p.Children.Add(ParamDecl());
            p.Children.Add(ParDecls());
            return p;
        }

        Node ParDecls()
        {
            if (checkToken(","))
            {
                Node parDecls = new Node("ParDecls");
                parDecls.Children.Add(match(","));
                parDecls.Children.Add(ParamDecl());
                parDecls.Children.Add(ParDecls());
                return parDecls;
            }
            return null;
        }

        Node ParamDecl()
        {
            Node paramDecl = new Node("ParamDecl");
            paramDecl.Children.Add(match(Token_Class.Identifier));
            paramDecl.Children.Add(match(":"));
            paramDecl.Children.Add(Datatype());
            return paramDecl;
        }

        Node Datatype()
        {
            Node dt = new Node("Datatype");
            if (checkToken("Array"))
            {
                dt.Children.Add(match("Array"));
                dt.Children.Add(match("<"));
                dt.Children.Add(Datatype());
                dt.Children.Add(match(">"));
            }
            else if (checkType(Token_Class.DataType))
            {
                dt.Children.Add(match(Token_Class.DataType));
            }
            else if (checkType(Token_Class.Identifier))
            {
                dt.Children.Add(match(Token_Class.Identifier));
            }
            else
            {
                string found = InputPointer < TokenStream.Count ? TokenStream[InputPointer].lex : "end of code";
                Errors.Error_List.Add("Parsing Error: Expected Datatype and " + found + " found");
                return null;
            }
            return dt;
        }

        Node Block()
        {
            Node block = new Node("Block");
            block.Children.Add(match("{"));
            block.Children.Add(Statements());
            block.Children.Add(match("}"));
            return block;
        }

        Node Statements()
        {
            if (isStmtStart())
            {
                Node stmts = new Node("Statements");
                stmts.Children.Add(Statement());
                stmts.Children.Add(State());
                return stmts;
            }
            else if (InputPointer < TokenStream.Count && !checkToken("}"))
            {
                Errors.Error_List.Add("Parsing Error: Expected Statement or } and " + TokenStream[InputPointer].lex + " found");
                InputPointer++;
                return Statements();
            }
            return null;
        }

        Node State()
        {
            if (isStmtStart())
            {
                Node state = new Node("State");
                state.Children.Add(Statement());
                state.Children.Add(State());
                return state;
            }
            else if (InputPointer < TokenStream.Count && !checkToken("}"))
            {
                Errors.Error_List.Add("Parsing Error: Expected Statement or } and " + TokenStream[InputPointer].lex + " found");
                InputPointer++;
                return State();
            }
            return null;
        }

        Node Statement()
        {
            Node stmt = new Node("Statement");
            if (checkToken("var") || checkToken("val"))
            {
                stmt.Children.Add(VarDecl());
            }
            else if (checkToken("if"))
            {
                stmt.Children.Add(IfStmt());
            }
            else if (checkToken("while"))
            {
                stmt.Children.Add(WhileStmt());
            }
            else if (checkToken("for"))
            {
                stmt.Children.Add(ForStmt());
            }
            else if (checkToken("return"))
            {
                stmt.Children.Add(ReturnStmt());
            }
            else if (checkToken("print"))
            {
                stmt.Children.Add(PrintStmt());
            }
            else if (checkToken("break"))
            {
                stmt.Children.Add(match("break"));
            }
            else if (checkToken("continue"))
            {
                stmt.Children.Add(match("continue"));
            }
            else
            {
                stmt.Children.Add(AssignOrCall());
            }
            return stmt;
        }

        Node VarDecl()
        {
            Node varDecl = new Node("VarDecl");
            varDecl.Children.Add(VarKind());
            varDecl.Children.Add(match(Token_Class.Identifier));
            varDecl.Children.Add(VarRest());
            return varDecl;
        }

        Node VarKind()
        {
            Node kind = new Node("VarKind");
            if (checkToken("val"))
            {
                kind.Children.Add(match("val"));
            }
            else
            {
                kind.Children.Add(match("var"));
            }
            return kind;
        }

        Node VarRest()
        {
            Node rest = new Node("VarRest");
            if (checkToken("="))
            {
                rest.Children.Add(match("="));
                rest.Children.Add(Expression());
            }
            else
            {
                rest.Children.Add(match(":"));
                rest.Children.Add(Datatype());
                rest.Children.Add(VarInit());
            }
            return rest;
        }

        Node VarInit()
        {
            if (checkToken("="))
            {
                Node init = new Node("VarInit");
                init.Children.Add(match("="));
                init.Children.Add(Expression());
                return init;
            }
            return null;
        }

        Node IfStmt()
        {
            Node ifStmt = new Node("IfStmt");
            ifStmt.Children.Add(match("if"));
            ifStmt.Children.Add(Condition());
            ifStmt.Children.Add(Block());
            ifStmt.Children.Add(ElseClause());
            return ifStmt;
        }

        Node ElseClause()
        {
            if (checkToken("else"))
            {
                Node elseClause = new Node("ElseClause");
                elseClause.Children.Add(match("else"));
                elseClause.Children.Add(Block());
                return elseClause;
            }
            return null;
        }

        Node WhileStmt()
        {
            Node whileStmt = new Node("WhileStmt");
            whileStmt.Children.Add(match("while"));
            whileStmt.Children.Add(Condition());
            whileStmt.Children.Add(Block());
            return whileStmt;
        }

        Node ForStmt()
        {
            Node forStmt = new Node("ForStmt");
            forStmt.Children.Add(match("for"));
            forStmt.Children.Add(match(Token_Class.Identifier));
            forStmt.Children.Add(match("in"));
            forStmt.Children.Add(Expression());
            forStmt.Children.Add(RangeClause());
            forStmt.Children.Add(Block());
            return forStmt;
        }

        Node RangeClause()
        {
            if (checkToken(".."))
            {
                Node range = new Node("RangeClause");
                range.Children.Add(match(".."));
                range.Children.Add(Expression());
                return range;
            }
            return null;
        }

        Node ReturnStmt()
        {
            Node ret = new Node("ReturnStmt");
            ret.Children.Add(match("return"));
            ret.Children.Add(Expression());
            return ret;
        }

        Node PrintStmt()
        {
            Node printStmt = new Node("PrintStmt");
            printStmt.Children.Add(match("print"));
            printStmt.Children.Add(match("("));
            printStmt.Children.Add(ArgList());
            printStmt.Children.Add(match(")"));
            return printStmt;
        }

        Node AssignOrCall()
        {
            Node node = new Node("AssignOrCall");
            node.Children.Add(match(Token_Class.Identifier));
            node.Children.Add(Postfix());
            node.Children.Add(AssignRest());
            return node;
        }

        Node AssignRest()
        {
            if (checkToken("="))
            {
                Node rest = new Node("AssignRest");
                rest.Children.Add(match("="));
                rest.Children.Add(Expression());
                return rest;
            }
            return null;
        }

        Node Condition()
        {
            Node cond = new Node("Condition");
            cond.Children.Add(Expression());
            cond.Children.Add(CondRest());
            return cond;
        }

        Node CondRest()
        {
            if (checkToken("==") || checkToken("!=") || checkToken("<") ||
                checkToken(">") || checkToken("<=") || checkToken(">="))
            {
                Node rest = new Node("CondRest");
                rest.Children.Add(RelOp());
                rest.Children.Add(Expression());
                return rest;
            }
            return null;
        }

        Node Expression()
        {
            Node exp = new Node("Expression");
            exp.Children.Add(Term());
            exp.Children.Add(Exp());
            return exp;
        }

        Node Exp()
        {
            if (checkToken("+") || checkToken("-"))
            {
                Node exp = new Node("Exp");
                exp.Children.Add(AddOp());
                exp.Children.Add(Term());
                exp.Children.Add(Exp());
                return exp;
            }
            return null;
        }

        Node Term()
        {
            Node term = new Node("Term");
            term.Children.Add(Factor());
            term.Children.Add(Ter());
            return term;
        }

        Node Ter()
        {
            if (checkToken("*") || checkToken("/") || checkToken("%"))
            {
                Node ter = new Node("Ter");
                ter.Children.Add(MultOp());
                ter.Children.Add(Factor());
                ter.Children.Add(Ter());
                return ter;
            }
            return null;
        }

        Node Factor()
        {
            Node factor = new Node("Factor");
            if (checkType(Token_Class.Identifier))
            {
                factor.Children.Add(match(Token_Class.Identifier));
                factor.Children.Add(Postfix());
            }
            else if (isConstant())
            {
                factor.Children.Add(Constant());
            }
            else if (checkToken("("))
            {
                factor.Children.Add(match("("));
                factor.Children.Add(Condition());
                factor.Children.Add(match(")"));
            }
            else if (checkToken("["))
            {
                factor.Children.Add(match("["));
                factor.Children.Add(ArgList());
                factor.Children.Add(match("]"));
            }
            else if (checkToken("new"))
            {
                factor.Children.Add(match("new"));
                factor.Children.Add(match(Token_Class.Identifier));
                factor.Children.Add(match("("));
                factor.Children.Add(ArgList());
                factor.Children.Add(match(")"));
            }
            else if (checkToken("input"))
            {
                factor.Children.Add(match("input"));
                factor.Children.Add(match("("));
                factor.Children.Add(match(")"));
            }
            else if (checkToken("-") || checkToken("!"))
            {
                factor.Children.Add(match(TokenStream[InputPointer].lex));
                factor.Children.Add(Factor());
            }
            else
            {
                string found = InputPointer < TokenStream.Count ? TokenStream[InputPointer].lex : "end of code";
                Errors.Error_List.Add("Parsing Error: Expected Expression and " + found + " found");
                return null;
            }
            return factor;
        }

        Node Postfix()
        {
            if (checkToken("."))
            {
                Node post = new Node("Postfix");
                post.Children.Add(match("."));
                post.Children.Add(match(Token_Class.Identifier));
                post.Children.Add(Postfix());
                return post;
            }
            else if (checkToken("("))
            {
                Node post = new Node("Postfix");
                post.Children.Add(match("("));
                post.Children.Add(ArgList());
                post.Children.Add(match(")"));
                post.Children.Add(Postfix());
                return post;
            }
            else if (checkToken("["))
            {
                Node post = new Node("Postfix");
                post.Children.Add(match("["));
                post.Children.Add(Expression());
                post.Children.Add(match("]"));
                post.Children.Add(Postfix());
                return post;
            }
            return null;
        }

        Node Constant()
        {
            Node c = new Node("Constant");
            c.Children.Add(match(TokenStream[InputPointer].token_type));
            return c;
        }

        Node RelOp()
        {
            Node op = new Node("RelOp");
            op.Children.Add(match(TokenStream[InputPointer].lex));
            return op;
        }

        Node AddOp()
        {
            Node op = new Node("AddOp");
            op.Children.Add(match(TokenStream[InputPointer].lex));
            return op;
        }

        Node MultOp()
        {
            Node op = new Node("MultOp");
            op.Children.Add(match(TokenStream[InputPointer].lex));
            return op;
        }

        Node ArgList()
        {
            if (isExprStart())
            {
                Node argList = new Node("ArgList");
                argList.Children.Add(Arguments());
                return argList;
            }
            return null;
        }

        Node Arguments()
        {
            Node args = new Node("Arguments");
            args.Children.Add(Expression());
            args.Children.Add(Arg());
            return args;
        }

        Node Arg()
        {
            if (checkToken(","))
            {
                Node arg = new Node("Arg");
                arg.Children.Add(match(","));
                arg.Children.Add(Expression());
                arg.Children.Add(Arg());
                return arg;
            }
            return null;
        }

        public Node match(Token_Class ExpectedToken)
        {
            if (InputPointer < TokenStream.Count)
            {
                if (ExpectedToken == TokenStream[InputPointer].token_type)
                {
                    InputPointer++;
                    Node newNode = new Node(ExpectedToken.ToString());
                    return newNode;
                }
                else
                {
                    Errors.Error_List.Add("Parsing Error: Expected "
                        + ExpectedToken.ToString() + " and " +
                        TokenStream[InputPointer].token_type.ToString() +
                        "  found");
                    InputPointer++;
                    return null;
                }
            }
            else
            {
                Errors.Error_List.Add("Parsing Error: Expected "
                        + ExpectedToken.ToString());
                InputPointer++;
                return null;
            }
        }

        public Node match(string ExpectedLexeme)
        {
            if (InputPointer < TokenStream.Count)
            {
                if (ExpectedLexeme == TokenStream[InputPointer].lex)
                {
                    InputPointer++;
                    Node newNode = new Node(ExpectedLexeme);
                    return newNode;
                }
                else
                {
                    Errors.Error_List.Add("Parsing Error: Expected "
                        + ExpectedLexeme + " and " +
                        TokenStream[InputPointer].lex +
                        "  found");
                    InputPointer++;
                    return null;
                }
            }
            else
            {
                Errors.Error_List.Add("Parsing Error: Expected "
                        + ExpectedLexeme);
                InputPointer++;
                return null;
            }
        }

        public static TreeNode PrintParseTree(Node root)
        {
            TreeNode tree = new TreeNode("Parse Tree");
            TreeNode treeRoot = PrintTree(root);
            if (treeRoot != null)
                tree.Nodes.Add(treeRoot);
            return tree;
        }

        static TreeNode PrintTree(Node root)
        {
            if (root == null || root.Name == null)
                return null;
            TreeNode tree = new TreeNode(root.Name);
            if (root.Children.Count == 0)
                return tree;
            foreach (Node child in root.Children)
            {
                if (child == null)
                    continue;
                tree.Nodes.Add(PrintTree(child));
            }
            return tree;
        }
    }
}
