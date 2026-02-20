# Infix to Postfix Expression Evaluator

A C# console application that parses, converts, and evaluates mathematical and logical expressions written in standard infix notation. It implements the core stages of an interpreter pipeline: lexical analysis, parsing, and evaluation.

## What it Does

You type an expression like `x ^ 2 + y > 10 and not z`, the program tokenises it, converts it to postfix (Reverse Polish Notation) using the Shunting Yard algorithm, prompts you for any variable values, then evaluates it and returns a result.

## Supported Syntax

**Arithmetic:** `+`, `-`, `*`, `/`, `^` (exponentiation)

**Comparison:** `<`, `<=`, `>`, `>=`, `=`, `!=`

**Logic:** `and`, `or`, `not`

**Literals:** integers, floats (`3.14`), booleans (`true`, `false`)

**Variables:** any identifier (e.g. `x`, `myVar`) — values are prompted at runtime

**Grouping:** parentheses `(` `)`

**Unary minus:** `-x`, `-(a + b)`

## Pipeline

The evaluator follows three distinct stages:

**1. Lexical analysis (`TokeniseInfix`)** — scans the raw input character by character and produces a stream of typed tokens. Handles multi-character operators (`<=`, `!=`), keyword operators (`and`, `or`, `not`), floating point literals, booleans, identifiers, and disambiguates unary vs binary `-` based on context.

**2. Parsing (`InfixToPostfix`)** — applies Dijkstra's Shunting Yard algorithm to reorder the token stream into postfix notation, correctly handling operator precedence, left/right associativity, and parentheses.

**3. Evaluation (`EvaluatePostfix`)** — walks the postfix token list using a value stack, applying operators to their operands. Enforces type safety at runtime: arithmetic operators require numeric operands, `and`/`or`/`not` require booleans.

## Type System

The evaluator supports two value types — `Number` (stored as `double`) and `Bool`. Mixing types across an operator raises a descriptive runtime error, e.g. attempting `3 + true` or `x and 5`.

## Example Session

```
Expression Solver (infix).
Supported: + - * / ^, unary -, and/or/not, < <= > >= = !=

expr> x ^ 2 + 4 > 10 and not z
Enter value for x: 4
Enter value for z: false
= true

expr> (a + b) * -c
Enter value for a: 3
Enter value for b: 7
Enter value for c: 2
= -20
```

## How to Run

```bash
dotnet run
```

Or compile and run the single file directly:

```bash
csc InfixPostfix.cs && mono InfixPostfix.exe   # Mono
dotnet-script InfixPostfix.cs                  # dotnet-script
```
