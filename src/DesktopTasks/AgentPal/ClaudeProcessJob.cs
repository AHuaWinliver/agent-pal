// SPDX-License-Identifier: Apache-2.0
#if !AGENT_PAL_LINUX
using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace AgentPal
{
    // An unnamed, per-request job only contains the process launched by this
    // runner and its descendants. Closing a completed job does not kill tools
    // intentionally left running; termination is explicit, on cancellation.
    internal sealed class ClaudeProcessJob : IDisposable
    {
        private readonly object sync=new object();
        private IntPtr handle;
        private bool assigned;
        internal ClaudeProcessJob(){handle=CreateJobObject(IntPtr.Zero,null);}
        internal void Assign(Process process)
        {lock(sync){if(handle!=IntPtr.Zero)try{assigned=AssignProcessToJobObject(handle,process.Handle);}catch(InvalidOperationException){} }}
        internal bool Terminate()
        {lock(sync){return assigned&&handle!=IntPtr.Zero&&TerminateJobObject(handle,1223);}}
        public void Dispose(){lock(sync){if(handle!=IntPtr.Zero){CloseHandle(handle);handle=IntPtr.Zero;}}}
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]private static extern IntPtr CreateJobObject(IntPtr attributes,string name);
        [DllImport("kernel32.dll",SetLastError=true)][return:MarshalAs(UnmanagedType.Bool)]private static extern bool AssignProcessToJobObject(IntPtr job,IntPtr process);
        [DllImport("kernel32.dll",SetLastError=true)][return:MarshalAs(UnmanagedType.Bool)]private static extern bool TerminateJobObject(IntPtr job,uint exitCode);
        [DllImport("kernel32.dll")][return:MarshalAs(UnmanagedType.Bool)]private static extern bool CloseHandle(IntPtr handle);
    }
}
#endif
