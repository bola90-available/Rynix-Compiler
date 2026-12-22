using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Rynix_Compiler
{
    public static class Rynix_Compiler
    {
        public static Scanner Jason_Scanner = new Scanner();
        public static Parser Jason_Parser = new Parser();
        public static SemanticAnalyzer Jason_Semantic = new SemanticAnalyzer();
        public static Node treeroot;
       
        public static List<string> Lexemes= new List<string>();
        public static List<Token> TokenStream = new List<Token>();


        public static void Start_Compiling(string SourceCode) //character by character
        {
            //Scanner
 
            Jason_Scanner.StartScanning(SourceCode);
            //Parser
            Jason_Parser.StartParsing(TokenStream);
            treeroot = Jason_Parser.root;
            //Semantic Analysis
            if (Errors.Error_List.Count == 0 && treeroot != null)
            {
                Jason_Semantic.StartAnalyzing(treeroot);
            }
        } 


        static void SplitLexemes(string SourceCode)
        {
            string[] Lexemes_arr=SourceCode.Split(' ');
            for(int i=0; i< Lexemes_arr.Length; i++)
            {
                if(Lexemes_arr[i].Contains("\r\n"))
                {
                    Lexemes_arr[i] = Lexemes_arr[i].Replace("\r\n", string.Empty);
                }
                Lexemes.Add(Lexemes_arr[i]);
            }

        }

        
    }
}
