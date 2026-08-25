using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace HuntEspPrototype;

public sealed class MemoryReader : IDisposable
{
    private readonly Process process;
    private readonly IntPtr baseAddress;
    private bool disposed;

    [DllImport("kernel32.dll")]
    private static extern bool ReadProcessMemory(
        IntPtr hProcess,
        IntPtr lpBaseAddress,
        byte[] lpBuffer,
        int dwSize,
        out IntPtr lpNumberOfBytesRead);

    public MemoryReader(Process process)
    {
        this.process = process ?? throw new ArgumentNullException(nameof(process));
        
        try
        {
            baseAddress = process.MainModule?.BaseAddress ?? IntPtr.Zero;
            if (baseAddress == IntPtr.Zero)
                throw new InvalidOperationException("Cannot get process base address");
                
            Console.WriteLine($"✅ MemoryReader initialized for {process.ProcessName} (PID: {process.Id})");
            Console.WriteLine($"📍 Base address: 0x{baseAddress:X}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ MemoryReader error: {ex.Message}");
            throw;
        }
    }

    public bool Read<T>(IntPtr address, out T value) where T : struct
    {
        value = default;
        int size = Marshal.SizeOf<T>();
        byte[] buffer = new byte[size];

        if (!ReadProcessMemory(process.Handle, address, buffer, size, out _))
            return false;

        GCHandle handle = GCHandle.Alloc(buffer, GCHandleType.Pinned);
        try
        {
            value = Marshal.PtrToStructure<T>(handle.AddrOfPinnedObject());
            return true;
        }
        finally
        {
            handle.Free();
        }
    }

    public IntPtr ResolvePointer(IntPtr address, int[] offsets)
    {
        IntPtr current = address;
        foreach (int offset in offsets)
        {
            if (!Read(current, out IntPtr next))
                return IntPtr.Zero;
            current = next + offset;
        }
        return current;
    }

    public IntPtr BaseAddress => baseAddress;

    public void Dispose()
    {
        if (!disposed)
        {
            disposed = true;
        }
    }
}