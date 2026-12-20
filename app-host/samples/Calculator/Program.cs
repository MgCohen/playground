using AppHosting;
using Calculator.AppHost;

// The build registers the hosts of apphost.json. APPHOST_HOST selects the one to start.
return await AppEntry.Run<CalculatorApp>(args);
