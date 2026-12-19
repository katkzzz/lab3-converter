record Login(string Name, string Password);
record NewUser(string Name, string Password);
record Rights(string Name, string[] Modules);
record Ticket(string Owner, string Module);
record Account(string Name, string Hash, string Salt, string Role, string[] Modules);



