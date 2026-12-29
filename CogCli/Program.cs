using CogCli;

// cog: the COG command line. "cog help" lists the commands. COG_URL and COG_KEY_FILE set the node and the key;
// --url and --key override them.
return await CogCommandLine.RunAsync(args, Console.Out, Console.Error);
