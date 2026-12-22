# Rynix Compiler (Group 30)

A third-year project in the Computer Science Department at Ain Shams University for the Compilers course — a compiler for the Rynix programming language.

## What this project does

You type or load Rynix code in the desktop app, and the compiler runs three stages on it:
1. **Scanner** – reads the code and splits it into tokens (keywords, variable names, numbers, operators, etc.).
2. **Parser** – checks if the tokens follow the Rynix grammar rules and builds a parse tree.
3. **Semantic Analyzer** – checks that the code makes logical sense (declared variables, matching types, scopes, function arguments, and return types) and reports any errors.

## Who did what

- **Milestone 1 – Scanner**
  - What it does: Tokenizes Rynix source code.
  - Done by: **Maria Hany** & **Youssef Hany Barakat**

- **Milestone 2 – Rynix Parser**
  - What it does: Defines the Rynix grammar and builds the parse tree.
  - Done by: **Amr Ayman Hafiz** & **Sarah Ahmed Elsayed**

- **Milestone 3 – Rynix Semantic Analyzer**
  - What it does: Checks scopes, types, declarations, conditions, functions, and expressions using a symbol table.
  - Done by: **Elina Maged Samir** & **Bola Nagy Farid**

## Project contents

- `Rynix_Compiler/` – C# Windows Forms compiler source code (Scanner, Parser, Semantic Analyzer, and UI).
- `TestPrograms/` – Sample Rynix programs for testing.
- `Rynix_Compiler.sln` – Visual Studio solution file.
