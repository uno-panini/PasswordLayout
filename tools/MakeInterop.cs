// Build-time import of Windows' own UI Automation type library.
using System;
using System.IO;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;

internal sealed class MakeInterop : ITypeLibImporterNotifySink
{
    [DllImport("oleaut32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
    static extern void LoadTypeLibEx(string file, int regKind, out ITypeLib library);

    public Assembly ResolveRef(object library) { return null; }
    public void ReportEvent(ImporterEventKind kind, int code, string message)
    {
        if (kind == ImporterEventKind.ERROR_REFTOINVALIDTYPELIB) Console.Error.WriteLine(message);
    }

    static void Main()
    {
        ITypeLib library;
        LoadTypeLibEx(Path.Combine(Environment.SystemDirectory, "UIAutomationCore.dll"), 2, out library);
        const string output = "WinUIA.dll";
        AssemblyBuilder assembly = new TypeLibConverter().ConvertTypeLibToAssembly(
            library, output, TypeLibImporterFlags.None, new MakeInterop(),
            null, null, "WinUIA", null);
        assembly.Save(output);
    }
}
