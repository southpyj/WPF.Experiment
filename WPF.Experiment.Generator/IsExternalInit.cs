// Compatibility shim for init-only and record support on older frameworks
namespace System.Runtime.CompilerServices
{
    // Compiler only needs the type definition; make it public to be safe across assemblies.
    public static class IsExternalInit { }
}
