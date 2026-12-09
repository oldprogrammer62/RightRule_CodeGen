---
name: rightrule_codegen_create_library
description: Builds RightRule_CodeGen library. This project will take a set of RightRule rules and/or data and generate the application code to register the rules and data, and apply rules.
---

## 1. Scope & Rules
The library must be developed in C#.
The library must be built using SOLID principles.
The code should be verbose and easily readable and separated into class files where appropriate (SOLID).

The purpose of this codegen library is to do the developers heavy lifting. It is paired with the rightrule_developer application that provides a data and rule simulation environment.

The public API will provide an entry that takes a List of filenames. The files will be used as source of the data and/or rules to generate source code for.
The library will have a configurable file location path.
The Rule input files will be found in the configured file location path
The Data input files will be found in the configured file location path

RightRule_CodeGen will expose a public API for processing Rules into source code
The Rule API will receive the input file name/names
The Rule API can receive the apply method.
If no apply method is specified then use ApplyRule()

RightRule_CodeGen should also be instantiable without a base file path.
Expose a public API that accepts a full path to a file to be loaded and processed.

RightRule_CodeGen will expose a public API for processing Data into source code
The Data API will receive the input file name/names

The output will be returned as a properly formatted string.
The generated code should include the following using directives
using RightRule;
using RightRule.Models;
using RightRule.ServiceRegister;
using RightRule.LanguageProcessor;

Do **NOT** make any code changes to RightRule
Do **NOT** make any code changes RightRule_Developer
Do **NOT** attempt any Git commits or Git pushes.

Convert Unicode characters into readable ASCII characters where applicable.
Consider '$', '>', '<', '=', '%', '@', '&' as readable characters that are expected in a rule definition

## RULES
Options
Rule application type: FIRST, ANY, ALL (Matches RightRule apply type)

Inputs
Sample Rules JSON input can be found in \InputSamples
Path to a file that contains a set of rules in JSON format, saved from RightRule_Developer.
The template for the rule registration can be found in \CodeTemplates. Filename: RuleRegistrationMethod_Template.txt

Outputs
Valid C# source code that will register the rules.
Each Context should produce valid C# source code as a private bool method where the method name is "RegisterRules_" followed by the Context name.
If the method produced contains more than 1 registration, the variable for the registration return should be unique, with a numeric suffix.
An additional method should be included that is called "ApplyRules". This method should take the Context name as a parameter.
**REMOVE** The generated files should be saved to \OutputFiles
**REMOVE** The generated files should be saved to the \OutputFiles, same level as \InputFiles.

## DATA
Options
Data structure to produce, single variable registration or Dictionary<string, object>() registration.

Inputs
Sample Data JSON input can be found in \InputSamples
Path to a file that contains a set of data in JSON format, saved from RightRule_Developer.
The template for the data registration can be found in \CodeTemplates. Filename: DataRegistrationMethod_Template.txt

Outputs
Valid C# source code that will register the data using the specified Data structure.
Each dataset should produce valid C# source code as a private bool method where the method name is "RegisterData_" followed by the Dataset name.
If the method produced contains more than 1 registration, the variable for the registration return should be unique, with a numeric suffix.
**REMOVE** The generated files should be saved to \OutputFiles
**REMOVE** The generated files should be saved to the \OutputFiles, same level as \InputFiles.

## TESTS
Write tests in XUnit that show how the library works.
Write tests in XUnit that prove the library works.

## 'Rules' Generated code expectations
The generated code should look and feel like production ready code.
There should be a top level method that calls the individual methods to register rules.
The top level function should take a 'Context' as a string parameter.
Each rule register method should return a boolean to indicate rules have been registered successfully.
The top level method should call all rule registration methods, regardless of 'Context'.
The top level function should then call the "Apply Rules" function, with a 'Context' string parameter and a enum param for FIRST, ANY, ALL.
The "Apply Rules" function should return the List of applied rules, this acts as the decision for the calling application to act on.
You need to decide how the calling application will call the top level function, this is important so the calling app can know if the process was successful or not, and what the decision is to act on.


