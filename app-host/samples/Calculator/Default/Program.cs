using AppHosting;

// Default use: no class of your own. apphost.json gives the hosts and the operations.
return await AppBuilder.Create(args).Run();
