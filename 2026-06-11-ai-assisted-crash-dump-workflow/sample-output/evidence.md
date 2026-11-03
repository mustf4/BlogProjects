# Crash evidence: CrashingWorker.exe-34568-1793560918.dmp

- Dump written 2026-11-01 19:21:58Z, 9 MB, SHA-256 A6F8760719D67A34
- Collected by EvidenceCollector on <machine>; the dump itself stays on this machine.

## E1: `eeversion`

```
10.0.1426.52326 free
Workstation mode
SOS Version: 10.0.15.501 retail build
```

## E2: `clrthreads`

```
ThreadCount:      8
UnstartedThread:  0
BackgroundThread: 7
PendingThread:    0
DeadThread:       0
Hosted Runtime:   no
                                                                                                            Lock
 DBG   ID     OSID ThreadOBJ           State GC Mode     GC Alloc Context                  Domain           Count Apt Exception
   6    1     5cd8 0000022850FC4760    21220 Preemptive  00000228558A9140:00000228558AB070 0000022850FD3450 -00001 MTA (Finalizer)
   0    2     4310 0000022850F77EF0  202a020 Preemptive  00000228558A5D38:00000228558A7030 0000022850FD3450 -00001 Ukn
   7    3     72f8 0000022852D8F9C0    2b220 Preemptive  0000000000000000:0000000000000000 0000022850FD3450 -00001 MTA
   8    4     86f4 000002284A432100  102b220 Preemptive  00000228558ADDE0:00000228558AF0B0 0000022850FD3450 -00001 MTA (Threadpool Worker)
   9    5     1474 000002284A440D50  302b220 Preemptive  00000228558A3460:00000228558A5010 0000022850FD3450 -00001 MTA (Threadpool Worker)
  10    6     736c 000002284A4459D0  202b220 Preemptive  00000228558A7110:00000228558A9050 0000022850FD3450 -00001 MTA
  11    7     237c 000002284A446390  102b220 Cooperative 00000228558B6630:00000228558B7030 0000022850FD3450 -00001 MTA (Threadpool Worker) System.FormatException 00000228558b1600
  12    8     8cb8 0000022851027370  102b220 Preemptive  00000228558B3388:00000228558B5010 0000022850FD3450 -00001 MTA (Threadpool Worker)
```

## E3: `pe -nested` on thread 11, the thread with System.FormatException

```
Exception object: 00000228558b1600
Exception type:   System.FormatException
Message:          The input string 'price' was not in a correct format.
InnerException:   <none>
StackTrace (generated):
    SP               IP               Function
    000000830017F450 00007FF92AC62CB2 System.Private.CoreLib!System.Number.ThrowFormatException[[System.Char, System.Private.CoreLib]](System.ReadOnlySpan`1<Char>)+0x52
    000000830017F490 00007FF92AC62A48 System.Private.CoreLib!System.Number.ParseDecimal[[System.Char, System.Private.CoreLib]](System.ReadOnlySpan`1<Char>, System.Globalization.NumberStyles, System.Globalization.NumberFormatInfo)+0x58
    000000830017F4F0 00007FF92A79D208 System.Private.CoreLib!System.Decimal.Parse(System.String, System.IFormatProvider)+0x48
    000000830017F540 00007FF8CB985CD1 CrashingWorker!Unknown+0x1e1
    000000830017F760 00007FF8CB9884E9 System.Private.CoreLib!System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw()+0x39
    000000830017F790 00007FF92A8E0828 System.Private.CoreLib!System.Threading.Tasks.Task+<>c.<ThrowAsync>b__124_1(System.Object)+0x18
    000000830017F7C0 00007FF92A8C90B1 System.Private.CoreLib!System.Threading.ThreadPoolWorkQueue.Dispatch()+0x181
    000000830017F840 00007FF92A8D6D09 System.Private.CoreLib!System.Threading.PortableThreadPool+WorkerThread.WorkerThreadStart()+0xf9
    000000830017F940 00007FF92A8B485B System.Private.CoreLib!System.Threading.Thread.StartCallback()+0x8b

StackTraceString: <none>
HResult: 80131537
```

## E4: `clrstack` on thread 11

```
OS Thread Id: 0x237c (11)
        Child SP               IP Call Site
000000830017DA80 00007ffa466f6464 [InlinedCallFrame: 000000830017da80]
000000830017DA80 00007ff92a90b6d5 [InlinedCallFrame: 000000830017da80]
000000830017DA20 00007FF92A90B6D5 System.Runtime.EH.DispatchEx(System.Runtime.StackFrameIterator ByRef, ExInfo ByRef) [/_/src/runtime/src/coreclr/nativeaot/Runtime.Base/src/System/Runtime/ExceptionHandling.cs @ 767]
000000830017F150 00007ff92b5c3b73 [SoftwareExceptionFrame: 000000830017f150]
000000830017F760 00007FF8CB9884E9 System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw() [/_/src/runtime/src/libraries/System.Private.CoreLib/src/System/Runtime/ExceptionServices/ExceptionDispatchInfo.cs @ 53]
000000830017F790 00007FF92A8E0828 System.Threading.Tasks.Task+<>c.<ThrowAsync>b__124_1(System.Object) [/_/src/runtime/src/libraries/System.Private.CoreLib/src/System/Threading/Tasks/Task.cs @ 1926]
000000830017F7C0 00007FF92A8C90B1 System.Threading.ThreadPoolWorkQueue.Dispatch() [/_/src/runtime/src/libraries/System.Private.CoreLib/src/System/Threading/ThreadPoolWorkQueue.cs @ 1051]
000000830017F840 00007FF92A8D6D09 System.Threading.PortableThreadPool+WorkerThread.WorkerThreadStart() [/_/src/runtime/src/libraries/System.Private.CoreLib/src/System/Threading/PortableThreadPool.WorkerThread.cs @ 118]
000000830017F940 00007FF92A8B485B System.Threading.Thread.StartCallback()
000000830017FB90 00007ff92b5c3b73 [DebuggerU2MCatchHandlerFrame: 000000830017fb90]
```

## E5: `dumpheap -stat -min 1000`

```
Statistics:
          MT Count TotalSize Class Name
7ff8cbac5358     1     2,160 System.Collections.Generic.Dictionary<System.UInt64, System.String>+Entry[]
7ff8cba822a8     2     3,408 System.Reflection.MethodInfo[]
7ff8cbbcf940     1     4,024 System.Threading.PortableThreadPool+HillClimbing+LogEntry[]
7ff8cba580e0     2     4,176 System.String[]
7ff8cba812b0     3     5,184 System.Reflection.RuntimeMethodInfo[]
7ff8cba735f8     1     5,640 System.Byte[]
7ff8cbb445a8     1     6,216 System.Runtime.CompilerServices.GenericCache<System.Runtime.CompilerServices.VirtualDispatchHelpers+VirtualResolutionData, System.IntPtr>+Entry[]
7ff8cba99620     2     6,912 System.Collections.Generic.Dictionary<System.Int32, System.String>+Entry[]
7ff8cb942308     1     8,184 System.Object[]
022850fd1300     2    10,536 Free
7ff8cb96b188     3    11,060 System.Int32[]
7ff8cbb10948     5    24,192 System.Collections.Generic.Dictionary<System.String, System.String>+Entry[]
7ff8cb96dd88     1    31,730 System.String
7ff8cba826e8     4    38,176 System.Collections.Generic.Dictionary<System.Int32, System.Diagnostics.Tracing.EventSource+EventMetadata>+Entry[]
Total 29 objects, 161,598 bytes
```

## E6: Last 2 lines of worker.log

```
2026-11-01T19:21:57.5762447Z worker 34568 started
2026-11-01T19:21:57.5823036Z imported 2 prices, 2 total
```

## E7: .NET Runtime events (ID 1026) for CrashingWorker.exe within 10 minutes of the dump

```
2026-11-01 19:21:58Z
Application: CrashingWorker.exe
CoreCLR Version: 10.0.1426.52326
.NET Version: 10.0.14
Description: The process was terminated due to an unhandled exception.
Exception Info: System.FormatException: The input string 'price' was not in a correct format.
   at System.Number.ThrowFormatException[TChar](ReadOnlySpan`1 value)
   at System.Number.ParseDecimal[TChar](ReadOnlySpan`1 value, NumberStyles styles, NumberFormatInfo info)
   at System.Decimal.Parse(String s, IFormatProvider provider)
   at PriceImporter.OnBatchReceived(Object sender, String[] lines) in <source>\CrashingWorker\Program.cs:line 43
   at System.Threading.Tasks.Task.<>c.<ThrowAsync>b__124_1(Object state)
   at System.Threading.ThreadPoolWorkQueue.Dispatch()
   at System.Threading.PortableThreadPool.WorkerThread.WorkerThreadStart()
   at System.Threading.Thread.StartCallback()
```
