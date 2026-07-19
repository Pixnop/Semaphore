using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("Semaphore.Pure.Tests")]

// Castle DynamicProxy (used by NSubstitute) needs access to internal interfaces
// to generate substitutes for them.
[assembly: InternalsVisibleTo("DynamicProxyGenAssembly2")]
