using DocKit.Host;
using Umpire.Hosts.Console;
using Umpire.Kernels;

return await AppBuilder<DocKitApp>.WithHost(new ConsoleHost(args)).Run();
