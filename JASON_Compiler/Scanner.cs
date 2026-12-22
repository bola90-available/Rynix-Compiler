
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

public enum Token_Class
{
    Identifier, Keyword, IntegerLiteral, FloatLiteral,
    StringLiteral, CharacterLiteral, DataType,
    BooleanLiteral, Operator, RangeOperator, Delimiter, NullLiteral
}
namespace JASON_Compiler
{


    public class Token
    {
        public string lex;
        public Token_Class token_type;
    }

    public class Scanner
    {
        public List<Token> Tokens = new List<Token>();
        Dictionary<string, Token_Class> ReservedWords = new Dictionary<string, Token_Class>();
        Dictionary<string, Token_Class> Operators = new Dictionary<string, Token_Class>();

        public Scanner()
        {

            ReservedWords.Add("var", Token_Class.Keyword);
            ReservedWords.Add("val", Token_Class.Keyword);
            ReservedWords.Add("fun", Token_Class.Keyword);
            ReservedWords.Add("class", Token_Class.Keyword);
            ReservedWords.Add("if", Token_Class.Keyword);
            ReservedWords.Add("else", Token_Class.Keyword);
            ReservedWords.Add("while", Token_Class.Keyword);
            ReservedWords.Add("for", Token_Class.Keyword);
            ReservedWords.Add("in", Token_Class.Keyword);
            ReservedWords.Add("return", Token_Class.Keyword);
            ReservedWords.Add("new", Token_Class.Keyword);
            ReservedWords.Add("print", Token_Class.Keyword);
            ReservedWords.Add("input", Token_Class.Keyword);
            ReservedWords.Add("break", Token_Class.Keyword);
            ReservedWords.Add("continue", Token_Class.Keyword);
            ReservedWords.Add("true", Token_Class.BooleanLiteral);
            ReservedWords.Add("false", Token_Class.BooleanLiteral);
            ReservedWords.Add("null", Token_Class.NullLiteral);
            ReservedWords.Add("Int", Token_Class.DataType);
            ReservedWords.Add("Float", Token_Class.DataType);
            ReservedWords.Add("String", Token_Class.DataType);
            ReservedWords.Add("Bool", Token_Class.DataType);
            ReservedWords.Add("Char", Token_Class.DataType);
            ReservedWords.Add("Array", Token_Class.DataType);
            ReservedWords.Add("Void", Token_Class.DataType);
            ReservedWords.Add("init", Token_Class.Keyword);
            Operators.Add(";", Token_Class.Delimiter);
            Operators.Add(",", Token_Class.Delimiter);
            Operators.Add("(", Token_Class.Delimiter);
            Operators.Add(")", Token_Class.Delimiter);
            Operators.Add("{", Token_Class.Delimiter);
            Operators.Add("}", Token_Class.Delimiter);
            Operators.Add("[", Token_Class.Delimiter);
            Operators.Add("]", Token_Class.Delimiter);
            Operators.Add(":", Token_Class.Delimiter);
            Operators.Add(".", Token_Class.Delimiter);
            Operators.Add("..", Token_Class.RangeOperator);
            Operators.Add("=", Token_Class.Operator);
            Operators.Add("%", Token_Class.Operator);
            Operators.Add("<", Token_Class.Operator);
            Operators.Add(">", Token_Class.Operator);
            Operators.Add("!", Token_Class.Operator);
            Operators.Add("+", Token_Class.Operator);
            Operators.Add("-", Token_Class.Operator);
            Operators.Add("*", Token_Class.Operator);
            Operators.Add("/", Token_Class.Operator);
            Operators.Add("==", Token_Class.Operator);
            Operators.Add("!=", Token_Class.Operator);
            Operators.Add("<=", Token_Class.Operator);
            Operators.Add(">=", Token_Class.Operator);
            Operators.Add("&&", Token_Class.Operator);
            Operators.Add("||", Token_Class.Operator);



        }

        public void StartScanning(string SourceCode)
        {
            Tokens.Clear();
            Errors.Error_List.Clear();
            for (int i = 0; i < SourceCode.Length; i++)
            {
                int j = i;
                char CurrentChar = SourceCode[i];
                string CurrentLexeme = CurrentChar.ToString();

                if (char.IsWhiteSpace(CurrentChar))
                    continue;

                if (char.IsLetter(CurrentChar) || CurrentChar == '_') //if you read a character
                {
                    while (i + 1 < SourceCode.Length)
                    {
                        char NextChar = SourceCode[i + 1];
                        if (char.IsLetter(NextChar) || char.IsDigit(NextChar) || NextChar == '_')
                        {
                            i++;
                        }
                        else
                        {
                            break;
                        }

                    }
                    CurrentLexeme = SourceCode.Substring(j, i - j + 1);

                    if (i + 1 < SourceCode.Length &&
                        (SourceCode[i + 1] == '\'' || SourceCode[i + 1] == '"'))
                    {
                        Errors.Error_List.Add("Invalid character before quote: " + CurrentLexeme);
                    }
                    else
                    {
                        FindTokenClass(CurrentLexeme);
                    }
                }

                else if (CurrentChar >= '0' && CurrentChar <= '9')
                {

                    while (i + 1 < SourceCode.Length && char.IsDigit(SourceCode[i + 1]))
                    {
                        i++;
                    }
                    if (i + 1 < SourceCode.Length && (char.IsLetter(SourceCode[i + 1]) || SourceCode[i + 1] == '_'))
                    {
                        while (i + 1 < SourceCode.Length &&
                               (char.IsLetterOrDigit(SourceCode[i + 1]) ||
                                SourceCode[i + 1] == '_'))
                        {
                            i++;
                        }

                        CurrentLexeme = SourceCode.Substring(j, i - j + 1);
                        Errors.Error_List.Add("Invalid identifier: " + CurrentLexeme);
                        continue;
                    }

                    if (i + 1 < SourceCode.Length && SourceCode[i + 1] == '.' && i + 2 < SourceCode.Length && char.IsDigit(SourceCode[i + 2]))
                    {
                        i++;
                        while (i + 1 < SourceCode.Length && char.IsDigit(SourceCode[i + 1]))
                        {
                            i++;
                        }
                        if (i + 1 < SourceCode.Length && (char.IsLetter(SourceCode[i + 1]) || SourceCode[i + 1] == '_'))
                        {
                            while (i + 1 < SourceCode.Length &&
                                   (char.IsLetterOrDigit(SourceCode[i + 1]) || SourceCode[i + 1] == '_'))
                            {
                                i++;
                            }

                            CurrentLexeme = SourceCode.Substring(j, i - j + 1);
                            Errors.Error_List.Add("Invalid identifier: " + CurrentLexeme);
                            continue;
                        }
                    }
                    CurrentLexeme = SourceCode.Substring(j, i - j + 1);

                    bool malforedNum = false;
                    if (i + 2 < SourceCode.Length && SourceCode[i + 1] == '.' && SourceCode[i + 2] != '.' && char.IsDigit(SourceCode[i + 2]))
                    {
                        malforedNum = true;

                        while (i + 1 < SourceCode.Length && (char.IsDigit(SourceCode[i + 1]) || SourceCode[i + 1] == '.'))
                        {
                            i++;
                        }
                        CurrentLexeme = SourceCode.Substring(j, i - j + 1);
                        Errors.Error_List.Add("Malformed number: " + CurrentLexeme);

                    }
                    if (!malforedNum)
                    {
                        FindTokenClass(CurrentLexeme);
                    }

                }

                // single-line comments
                else if (i + 1 < SourceCode.Length && CurrentChar == '/' && SourceCode[i + 1] == '/')
                {
                    while (i < SourceCode.Length && SourceCode[i] != '\n')
                    { i++; }
                    i--;
                }
                //multi-line comments
                else if (CurrentChar == '/' && i + 1 < SourceCode.Length && SourceCode[i + 1] == '*')
                {
                    i += 2; // first letter after /*
                    bool commentClosed = false;
                    while (i + 1 < SourceCode.Length)
                    {
                        if (SourceCode[i] == '*' && SourceCode[i + 1] == '/')
                        {
                            i++;
                            commentClosed = true;
                            break;
                        }
                        i++;

                    }
                    if (!commentClosed)
                    {
                        Errors.Error_List.Add("Unclosed multi-line comment");
                        break;
                    }
                }
                else if (CurrentChar == '"')
                {
                    i++;

                    while (i < SourceCode.Length && SourceCode[i] != '"'
                        && SourceCode[i] != '\n' && SourceCode[i] != '\r')
                    {
                        i++;
                    }

                    if (i < SourceCode.Length && SourceCode[i] == '"')
                    {
                        CurrentLexeme = SourceCode.Substring(j, i - j + 1);
                        FindTokenClass(CurrentLexeme);
                    }
                    else
                    {
                        Errors.Error_List.Add("Unclosed string literal");
                        i--;
                    }
                }

                else if (CurrentChar == '\'')
                {
                    i++;

                    while (i < SourceCode.Length &&
                           SourceCode[i] != '\'' &&
                           SourceCode[i] != '\n' &&
                           SourceCode[i] != '\r')
                    {
                        i++;
                    }

                    if (i < SourceCode.Length && SourceCode[i] == '\'')
                    {
                        CurrentLexeme = SourceCode.Substring(j, i - j + 1);

                        if (CurrentLexeme.Length == 3)
                        {
                            FindTokenClass(CurrentLexeme);
                        }
                        else
                        {
                            Errors.Error_List.Add(
                                "Invalid character literal: " + CurrentLexeme);
                        }
                    }
                    else
                    {
                        Errors.Error_List.Add("Unclosed character literal");
                        i--;
                    }
                }

                else //handling 2-symbol operators
                {
                    if (i + 1 < SourceCode.Length && Operators.ContainsKey(SourceCode.Substring(i, 2)))
                    {
                        CurrentLexeme = SourceCode.Substring(i, 2);
                        i++;
                    }
                    else
                    {
                        CurrentLexeme = SourceCode.Substring(i, 1);
                    }
                    FindTokenClass(CurrentLexeme);

                }
            }

            JASON_Compiler.TokenStream = Tokens;
        }
        void FindTokenClass(string Lex)
        {
            Token_Class TC;
            Token Tok = new Token();
            Tok.lex = Lex;

            // Is it a reserved word?
            if (ReservedWords.ContainsKey(Lex))
            {
                TC = ReservedWords[Lex];
            }
            // Is it an identifier?
            else if (isIdentifier(Lex))
            {
                TC = Token_Class.Identifier;
            }
            // Is it a constant?
            else if (isConstant(Lex))
            {
                if (Lex.StartsWith("\""))
                    TC = Token_Class.StringLiteral;
                else if (Lex.StartsWith("'"))
                    TC = Token_Class.CharacterLiteral;
                else if (Lex.Contains("."))
                    TC = Token_Class.FloatLiteral;
                else
                    TC = Token_Class.IntegerLiteral;
            }
            // Is it an operator?
            else if (Operators.ContainsKey(Lex))
            {
                TC = Operators[Lex];
            }
            // Is it undefined?
            else
            {
                Errors.Error_List.Add("Unrecognized lexeme: " + Lex);
                return;
            }

            Tok.token_type = TC;
            Tokens.Add(Tok);
        }



        bool isIdentifier(string lex)
        {
            bool isValid = true;

            // Check if the lex is an identifier or not.
            if (string.IsNullOrEmpty(lex))
            {
                isValid = false;
            }
            else
            {
                if (!char.IsLetter(lex[0]) && lex[0] != '_')
                {
                    isValid = false;
                }

                for (int i = 1; i < lex.Length; i++)
                {
                    if (!char.IsLetterOrDigit(lex[i]) && lex[i] != '_')
                    {
                        isValid = false;
                        break;
                    }
                }
            }

            return isValid;
        }
        bool isConstant(string lex)
        {
            bool isValid = true;
            // Check if the lex is a constant (Number) or not.
            if (string.IsNullOrEmpty(lex))
            {
                isValid = false;
            }

            // Check if it is a String Literal
            else if (lex.Length >= 2 &&
                     lex[0] == '"' &&
                     lex[lex.Length - 1] == '"')
            {
                isValid = true;
            }

            // Check if it is a Character Literal
            else if (lex.Length == 3 &&
                     lex[0] == '\'' &&
                     lex[2] == '\'')
            {
                isValid = true;
            }

            // Check if it is an Integer or Float
            else
            {
                bool hasDot = false;
                int digitCount = 0;

                for (int i = 0; i < lex.Length; i++)
                {
                    if (char.IsDigit(lex[i]))
                    {
                        digitCount++;
                    }
                    else if (lex[i] == '.' &&
                             !hasDot &&
                             i > 0 &&
                             i < lex.Length - 1)
                    {
                        hasDot = true;
                    }
                    else
                    {
                        isValid = false;
                        break;
                    }
                }

                if (digitCount == 0)
                {
                    isValid = false;
                }
            }

            return isValid;
        }
    }
}