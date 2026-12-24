# System.Printing

[Docs](../README.md) > [API reference](README.md) > System.Printing

`System.Printing` lets you find printers, choose print settings and manage print jobs. Most apps only need `PrintDialog`, which the [Printing page](../documents/printing.md) teaches. Use this namespace when you want more control. [Member conventions](member-conventions.md) explains the members that follow a naming pattern.

The types come from the `ReachFramework` and `System.Printing` assemblies. The `ReactiveUI.RPF.Sdk` package adds both to a `UseWPF` project. To write pages to a printer, see `XpsDocumentWriter` in [System.Windows.Xps](system-windows-xps.md).

A print server is the machine or service that owns printers. A print queue is one printer as the operating system sees it. A print job is one document waiting in a queue.

RPF uses the Windows print spooler on Windows. It uses CUPS (Common UNIX Printing System), the print service of Linux and macOS, on those systems. The notes on this page about CUPS describe the `Portable` backend.

> [!WARNING]
> **Watch out: one thread per object.** Print servers, queues and jobs belong to the thread that created them. Using one from another thread throws `InvalidOperationException`. Create it on the thread that uses it.

> [!IMPORTANT]
> **Limit: printing is a preview feature.** Some behavior can differ from WPF, and printers differ too. Test on the printers you support.

## Print servers and queues

These types find printers and read their state.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `LocalPrintServer` | class | The print server of this computer. | `DefaultPrintQueue`, `GetDefaultPrintQueue` (static shortcut for the default printer), `GetPrintQueues`, `ConnectToPrintQueue`, `DisconnectFromPrintQueue` |
| `PrintServer` | class | A print server, with its printers and settings. | `GetPrintQueues`, `GetPrintQueue`, `InstallPrintQueue`, `DeletePrintQueue`, `Name` |
| `PrintQueue` | class | One printer, with its state, settings and jobs. | `FullName`, `NumberOfJobs`, `QueueStatus`, `UserPrintTicket`, `AddJob`, `GetPrintCapabilities`, `Pause`, `Resume`, `Purge`, `CreateXpsDocumentWriter` |
| `PrintQueueCollection` | class | A list of print queues. | `GetEnumerator`, `GetNonGenericEnumerator`, `Add`, `SyncRoot` |
| `PrintSystemObject` | class | The base of servers, queues, jobs, ports and drivers. | `Name`, `Parent`, `PropertiesCollection`, `Refresh`, `Commit`, `Dispose`. Protected: `Initialize`, `InternalDispose`, `IsDisposed`, `BaseAttributeNames` |
| `PrintSystemObjects` | class | The base of collections of print system objects. | `Dispose` |
| `PrintPort` | class | The connection a printer is attached to. | `Name` |
| `PrintFilter` | class | The base of drivers and print processors. | `Name` |
| `PrintDriver` | class | The software that knows how to talk to a printer model. | `Name` |
| `PrintProcessor` | class | The software that prepares job data for a driver. | `Name` |

Set a property and then call `Commit` to save it. Call `Refresh` to read the newest state.

```csharp
using System.Printing;

using var server = new LocalPrintServer();
foreach (var queue in server.GetPrintQueues())
{
    Console.WriteLine($"{queue.FullName}: {queue.NumberOfJobs} jobs");
}
```

> [!IMPORTANT]
> **Limit: CUPS has fewer features than Windows.** `ConnectToPrintQueue` and `DisconnectFromPrintQueue` fail with `PrintServerException`. You cannot open another server by name. Saving a server setting fails, and so does saving a queue setting that CUPS lacks.

On CUPS, `IsXpsDevice` is always `false`. A `UserPrintTicket` that you save lasts only while your app runs. Installing a printer needs administrator rights, and CUPS ignores the driver and print processor names. CUPS has no server settings, so `PrintServer` settings read as default values.

**What property reads throw.** Using a server, queue or job on another thread throws `InvalidOperationException`. A value that cannot be read throws a `PrintSystemException` subclass.

<details>
<summary><code>PrintQueue</code> members</summary>

**Names and descriptions**

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Name` | property | `string`, get | The queue name. |
| `FullName` | property | `string`, get | The name with the server path. |
| `ShareName` | property | `string`, get and set | The name other computers use. Reading it can throw `PrintSystemException`. |
| `Comment` | property | `string`, get and set | A free text note. Reading it can throw `PrintSystemException`. |
| `Location` | property | `string`, get and set | Where the printer is. Reading it can throw `PrintSystemException`. |
| `Description` | property | `string`, get | A text built by the print system. Reading it can throw `PrintSystemException`. |
| `HostingPrintServer` | property | `PrintServer`, get | The server that owns the queue. |

**Jobs**

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `AddJob` | method | `()` → `PrintSystemJobInfo`<br>`(string jobName)` → `PrintSystemJobInfo`<br>`(string jobName, PrintTicket printTicket)` → `PrintSystemJobInfo`<br>`(string jobName, string documentPath, bool fastCopy)` → `PrintSystemJobInfo`<br>`(string jobName, string documentPath, bool fastCopy, PrintTicket printTicket)` → `PrintSystemJobInfo` | Starts a job, or prints an XPS file. Throws `PrintJobException` when the job cannot start or the file cannot be read, and `NotSupportedException` for fast copy to a queue without XPS. |
| `GetJob` | method | `(int jobId)` → `PrintSystemJobInfo` | Returns one job by number. Throws `PrintJobException` when there is none. |
| `GetPrintJobInfoCollection` | method | `()` → `PrintJobInfoCollection` | Lists the jobs. Throws `PrintQueueException` when they cannot be listed. |
| `NumberOfJobs` | property | `int`, get | How many jobs wait. Reading it can throw `PrintSystemException`. |
| `CurrentJobSettings` | property | `PrintJobSettings`, get | The name and ticket for the next job. |
| `PrintingIsCancelled` | property | `bool`, get and set | Set it to stop data that is being sent. Default `false`. |
| `CreateXpsDocumentWriter` | method | static `(ref PrintDocumentImageableArea documentImageableArea)` → `XpsDocumentWriter`<br>static `(PrintQueue printQueue)` → `XpsDocumentWriter`<br>static `(ref double width, ref double height)` → `XpsDocumentWriter`<br>static `(string jobDescription, ref PrintDocumentImageableArea documentImageableArea)` → `XpsDocumentWriter`<br>static `(ref PrintDocumentImageableArea documentImageableArea, ref PageRangeSelection pageRangeSelection, ref PageRange pageRange)` → `XpsDocumentWriter`<br>static `(string jobDescription, ref PrintDocumentImageableArea documentImageableArea, ref PageRangeSelection pageRangeSelection, ref PageRange pageRange)` → `XpsDocumentWriter` | Creates a writer for this queue, or shows a dialog for you to pick one. |

**Control**

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Pause` | method | `()` → `void` | Pauses the printer. Throws `PrintQueueException` when the system refuses. |
| `Resume` | method | `()` → `void` | Starts it again. Throws the same. |
| `Purge` | method | `()` → `void` | Removes all jobs. Throws the same. |
| `Commit` | method | `()` → `void` | Saves changed settings. Throws `PrintCommitAttributesException` for settings it could not save. |
| `Refresh` | method | `()` → `void` | Reads the settings again. Throws `PrintQueueException` when it cannot. |

**Tickets and capabilities**

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `UserPrintTicket` | property | `PrintTicket`, get and set | The settings for this user. Reading it can throw `PrintSystemException`. |
| `DefaultPrintTicket` | property | `PrintTicket`, get and set | The settings for everyone. Reading it can throw `PrintSystemException`. |
| `GetPrintCapabilities` | method | `()` → `PrintCapabilities`<br>`(PrintTicket printTicket)` → `PrintCapabilities` | What the printer can do. Throws `PrintQueueException` when it cannot be asked, and `ArgumentOutOfRangeException` when the queue has a bad `ClientPrintSchemaVersion`. |
| `GetPrintCapabilitiesAsXml` | method | `()` → `MemoryStream`<br>`(PrintTicket printTicket)` → `MemoryStream` | The same as XML. Throws `PrintQueueException` and `ArgumentOutOfRangeException` in the same cases. |
| `MergeAndValidatePrintTicket` | method | `(PrintTicket basePrintTicket, PrintTicket deltaPrintTicket)` → `ValidationResult`<br>`(PrintTicket basePrintTicket, PrintTicket deltaPrintTicket, PrintTicketScope scope)` → `ValidationResult` | Merges two tickets and checks them. Throws `ArgumentOutOfRangeException` for an unknown scope. |
| `MaxPrintSchemaVersion` | property | static `int`, get | The highest ticket format version. |
| `ClientPrintSchemaVersion` | property | `int`, get | The version this queue object uses. |

**Printer settings**

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `QueueDriver` | property | `PrintDriver`, get and set | The driver. CUPS gives the make and model. Reading it can throw `PrintSystemException`. |
| `QueuePort` | property | `PrintPort`, get and set | The port. CUPS gives the device address. Reading it can throw `PrintSystemException`. |
| `QueuePrintProcessor` | property | `PrintProcessor`, get and set | The print processor. Limit: `null` on CUPS. Reading it can throw `PrintSystemException`. |
| `SeparatorFile` | property | `string`, get and set | A file printed between jobs. Limit: `null` on CUPS. Reading it can throw `PrintSystemException`. |
| `Priority` | property | `int`, get and set | The queue priority. CUPS reports 1. Reading `Priority` can throw `PrintSystemException`. |
| `DefaultPriority` | property | `int`, get and set | The priority of new jobs. Reading it can throw `PrintSystemException`. |
| `StartTimeOfDay` | property | `int`, get and set | When the printer starts, in minutes after midnight (UTC). CUPS reports 0. Reading it can throw `PrintSystemException`. |
| `UntilTimeOfDay` | property | `int`, get and set | When it stops. CUPS reports 0. Reading it can throw `PrintSystemException`. |
| `AveragePagesPerMinute` | property | `int`, get | The speed of the printer. Reading it can throw `PrintSystemException`. |
| `IsXpsDevice` | property | `bool`, get | Whether the printer takes XPS. Limit: `false` on CUPS. |
| `InPartialTrust` | property | `bool`, get and set | A stored flag from WPF. Default `false`. |
| `QueueAttributes` | property | `PrintQueueAttributes`, get | The queue settings as flags. CUPS reports only `Queued` and `Shared`. Reading it can throw `PrintSystemException`. |
| `QueueStatus` | property | `PrintQueueStatus`, get | The state as flags. Reading it can throw `PrintSystemException`. |

**Settings from `QueueAttributes`**

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `IsQueued`, `IsDirect`, `IsShared`, `IsHidden`, `IsPublished` | property | `bool`, get | Whether the matching attribute is set. |
| `KeepPrintedJobs`, `ScheduleCompletedJobsFirst` | property | `bool`, get | Whether the matching attribute is set. |
| `IsDevQueryEnabled`, `IsBidiEnabled`, `IsRawOnlyEnabled` | property | `bool`, get | Whether the matching attribute is set. |

**States from `QueueStatus` that CUPS can report**

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `IsPaused`, `IsPrinting`, `IsInError`, `IsOffline`, `IsOutOfPaper`, `IsPaperJammed` | property | `bool`, get | Whether the matching state is set. |
| `IsTonerLow`, `HasToner`, `IsDoorOpened`, `IsOutputBinFull`, `IsInitializing`, `IsNotAvailable` | property | `bool`, get | Whether the matching state is set. `HasToner` is `false` only when the toner is empty. |

**States from `QueueStatus` that only Windows reports**

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `IsBusy`, `IsWaiting`, `IsProcessing`, `IsWarmingUp`, `IsIOActive`, `IsPowerSaveOn` | property | `bool`, get | Whether the matching state is set. |
| `IsManualFeedRequired`, `HasPaperProblem`, `PagePunt`, `IsOutOfMemory`, `IsServerUnknown` | property | `bool`, get | Whether the matching state is set. |
| `IsPendingDeletion`, `NeedUserIntervention` | property | `bool`, get | Whether the matching state is set. |

</details>

<details>
<summary><code>PrintServer</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Name` | property | `string`, get | The server name. Setting it throws `PrintServerException`. |
| `GetPrintQueue` | method | `(string printQueueName)` → `PrintQueue`<br>`(string printQueueName, string[] propertiesFilter)` → `PrintQueue` | Opens one queue. Throws `PrintQueueException` when there is none. |
| `GetPrintQueues` | method | `()` → `PrintQueueCollection`<br>`(EnumeratedPrintQueueTypes[] enumerationFlag)` → `PrintQueueCollection`<br>`(PrintQueueIndexedProperty[] propertiesFilter)` → `PrintQueueCollection`<br>`(string[] propertiesFilter)` → `PrintQueueCollection`<br>`(PrintQueueIndexedProperty[] propertiesFilter, EnumeratedPrintQueueTypes[] enumerationFlag)` → `PrintQueueCollection`<br>`(string[] propertiesFilter, EnumeratedPrintQueueTypes[] enumerationFlag)` → `PrintQueueCollection` | Lists queues. Throws `PrintServerException` when they cannot be listed. |
| `InstallPrintQueue` | method | `(string printQueueName, string driverName, string[] portNames, string printProcessorName, PrintPropertyDictionary initialParameters)` → `PrintQueue`<br>`(string printQueueName, string driverName, string[] portNames, string printProcessorName, PrintQueueAttributes printQueueAttributes)` → `PrintQueue`<br>`(string printQueueName, string driverName, string[] portNames, string printProcessorName, PrintQueueAttributes printQueueAttributes, PrintQueueStringProperty printQueueProperty, int printQueuePriority, int printQueueDefaultPriority)` → `PrintQueue`<br>`(string printQueueName, string driverName, string[] portNames, string printProcessorName, PrintQueueAttributes printQueueAttributes, string printQueueShareName, string printQueueComment, string printQueueLocation, string printQueueSeparatorFile, int printQueuePriority, int printQueueDefaultPriority)` → `PrintQueue` | Adds a printer. Throws `PrintServerException` when it cannot, and `PrintQueueException` when the name, driver or ports are missing. |
| `DeletePrintQueue` | method | static `(PrintQueue printQueue)` → `bool`<br>static `(string printQueueName)` → `bool` | Removes a printer. |
| `Commit` | method | `()` → `void` | Saves changed settings. Throws `PrintCommitAttributesException` for refused settings. |
| `Refresh` | method | `()` → `void` | Reads the settings again. Throws `PrintServerException` when it cannot. |
| `DefaultSpoolDirectory` | property | `string`, get and set | The folder for waiting jobs. |
| `PortThreadPriority` | property | `ThreadPriority`, get and set | The priority of port threads. |
| `DefaultPortThreadPriority` | property | `ThreadPriority`, get | The default for that priority. |
| `SchedulerPriority` | property | `ThreadPriority`, get and set | The priority of the job scheduler thread. |
| `DefaultSchedulerPriority` | property | `ThreadPriority`, get | The default for that priority. |
| `BeepEnabled` | property | `bool`, get and set | Whether the server beeps on errors. |
| `NetPopup` | property | `bool`, get and set | Whether a job sends a network message. |
| `EventLog` | property | `PrintServerEventLoggingTypes`, get and set | Which events are logged. |
| `MajorVersion` | property | `int`, get | The system's major version. |
| `MinorVersion` | property | `int`, get | The system's minor version. |
| `RestartJobOnPoolTimeout` | property | `int`, get and set | The wait in seconds before a pool restarts a job. |
| `RestartJobOnPoolEnabled` | property | `bool`, get and set | Whether a pool restarts a failed job. |
| `SubSystemVersion` | property | `byte`, get | Limit: always 0. |
| `IsDelayInitialized` | property | protected `bool`, get and set | Protected. Says that the settings load on first use. |

</details>

## Jobs

These types add jobs to a queue and watch them.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `PrintSystemJobInfo` | class | One job in a queue, with its progress. | `JobName`, `JobStatus`, `NumberOfPagesPrinted`, `JobStream`, `Cancel`, `Pause`, `Resume`, `Restart`, `Get` |
| `PrintJobInfoCollection` | class | The jobs of a queue. | `GetEnumerator`, `GetNonGenericEnumerator`, `Add` |
| `PrintJobSettings` | class | The name and ticket for the next job on a queue. | `CurrentPrintTicket`, `Description` |
| `PrintQueueStream` | class | A stream that sends bytes to a job. | `Write`, `Close`, `JobIdentifier`, `HandlePackagingProgressEvent` |
| `PrintDocumentImageableArea` | class | The paper size and the part the printer can draw on. | `MediaSizeWidth`, `MediaSizeHeight`, `OriginWidth`, `ExtentWidth`, `ExtentHeight` |
| `PrintJobStatus` | enum | The state of a job. Values can be combined. | See the values below. |
| `PrintJobPriority` | enum | How early a job prints. | Values: `None`, `Minimum`, `Default`, `Maximum` |
| `PrintJobType` | enum | The kind of data in a job. | Values: `None`, `Xps`, `Legacy` |

`AddJob(jobName, documentPath, fastCopy)` prints an XPS file. XPS is an old page format that few people use now. See [System.Windows.Xps](system-windows-xps.md). `PrintQueueStream.SetLength` always throws `NotSupportedException`, and `PrintSystemJobInfo.Commit` does too.

> [!WARNING]
> **Watch out: fast copy needs an XPS printer.** With `fastCopy` set to `true`, RPF sends the file unchanged. A queue that does not take XPS, such as a CUPS printer, throws `NotSupportedException`. Pass `false` so RPF converts the pages.

<details>
<summary><code>PrintSystemJobInfo</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Get` | method | static `(PrintQueue printQueue, int jobIdentifier)` → `PrintSystemJobInfo` | Returns one job of a queue. Throws `PrintJobException` for a `null` queue or a missing job. |
| `JobName` | property | `string`, get and set | The job name. You can set it. |
| `JobIdentifier` | property | `int`, get | The job number. |
| `Submitter` | property | `string`, get | The user who sent the job. |
| `HostingPrintQueue` | property | `PrintQueue`, get | The queue of the job. |
| `HostingPrintServer` | property | `PrintServer`, get | The server of that queue. |
| `Priority` | property | `PrintJobPriority`, get | The priority of the job. |
| `PositionInPrintQueue` | property | `int`, get | Its place in the queue, from 1. |
| `NumberOfPages` | property | `int`, get | The pages in the job. |
| `NumberOfPagesPrinted` | property | `int`, get | The pages printed so far. |
| `JobSize` | property | `int`, get | The size in bytes. |
| `TimeJobSubmitted` | property | `DateTime`, get | When the job was sent. |
| `TimeSinceStartedPrinting` | property | `int`, get | Milliseconds since printing started, or 0. |
| `StartTimeOfDay` | property | `int`, get | The earliest time to print. CUPS reports 0. |
| `UntilTimeOfDay` | property | `int`, get | The latest time. CUPS reports 0. |
| `JobStatus` | property | `PrintJobStatus`, get | The state as flags. |
| `JobStream` | property | `Stream`, get | The stream that takes the job data. |
| `IsPaused`, `IsPrinting`, `IsPrinted`, `IsCompleted`, `IsDeleted`, `IsInError` | property | `bool`, get | Whether the matching state is set. |
| `IsBlocked`, `IsSpooling` | property | `bool`, get | Whether the matching state is set. |
| `IsDeleting`, `IsOffline`, `IsPaperOut`, `IsRestarted`, `IsRetained`, `IsUserInterventionRequired` | property | `bool`, get | Whether the matching state is set. Limit: CUPS never sets these. |
| `Cancel` | method | `()` → `void` | Removes the job. Throws `PrintJobException` when it is already gone or refused. |
| `Pause` | method | `()` → `void` | Pauses the job. Throws `PrintJobException` when it is already gone or refused. |
| `Resume` | method | `()` → `void` | Resumes the job. Throws `PrintJobException` when it is already gone or refused. |
| `Restart` | method | `()` → `void` | Prints the job again. Throws `PrintJobException` when it is already gone or refused. |
| `Refresh` | method | `()` → `void` | Reads the values again. Throws `PrintJobException` when it cannot. |
| `Commit` | method | `()` → `void` | Limit: always throws `NotSupportedException`. |

</details>

<details>
<summary><code>PrintQueueStream</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `PrintQueueStream` | constructor | `(PrintQueue printQueue, string printJobName)`<br>`(PrintQueue printQueue, string printJobName, bool commitDataOnClose)`<br>`(PrintQueue printQueue, string printJobName, bool commitDataOnClose, PrintTicket printTicket)` | Starts a job. Throws `PrintJobException` when the job cannot start. |
| `HandlePackagingProgressEvent` | method | `(object sender, PackagingProgressEventArgs e)` | Hands finished pages to the printer. Throws `PrintJobException` when that fails, and `PrintingCanceledException` when the job was canceled. |

</details>

<details>
<summary><code>PrintJobStatus</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `None` | value | `0` | No state. |
| `Paused` | value | `1` | Paused. |
| `Error` | value | `2` | Has an error. |
| `Deleting` | value | `4` | Being removed. |
| `Spooling` | value | `8` | Still being sent. |
| `Printing` | value | `16` | Printing now. |
| `Offline` | value | `32` | The printer is offline. |
| `PaperOut` | value | `64` | No paper. |
| `Printed` | value | `128` | Printed. |
| `Deleted` | value | `256` | Removed. |
| `Blocked` | value | `512` | Stopped by the printer. |
| `UserIntervention` | value | `1024` | Someone must act. |
| `Restarted` | value | `2048` | Restarted. |
| `Completed` | value | `4096` | Finished. |
| `Retained` | value | `8192` | Kept after printing. |

</details>

## Print tickets and paper

A print ticket is a set of print settings, such as paper size and number of copies. A `null` setting means the ticket does not choose, so the printer decides.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `PrintTicket` | class | The settings for a job, a document or a page. | `CopyCount`, `PageOrientation`, `PageMediaSize`, `Duplexing`, `OutputColor`, `PagesPerSheet`, `PageScalingFactor` (a percentage), `Clone`, `SaveTo`, `GetXmlStream`, `PropertyChanged` |
| `PageMediaSize` | class | A paper size, by name or by width and height. | `PageMediaSizeName`, `Width`, `Height` |
| `PageResolution` | class | A print resolution in dots per inch, or a quality level. | `X`, `Y`, `QualitativeResolution` |
| `PageMediaSizeName` | enum | Standard paper names. | See the values below. |
| `PageMediaType` | enum | The kind of paper. | See the values below. |
| `PageOrientation` | enum | Which way the page is turned. | Values: `Unknown`, `Landscape`, `Portrait`, `ReverseLandscape`, `ReversePortrait` |
| `Duplexing` | enum | Printing on one side or both sides. | Values: `Unknown`, `OneSided`, `TwoSidedShortEdge`, `TwoSidedLongEdge` |
| `Collation` | enum | Whether copies come out as complete sets. | Values: `Unknown`, `Collated`, `Uncollated` |
| `OutputColor` | enum | Color or black and white output. | Values: `Unknown`, `Color`, `Grayscale`, `Monochrome` |
| `OutputQuality` | enum | How carefully the printer draws. | Values: `Unknown`, `Automatic`, `Draft`, `Fax`, `High`, `Normal`, `Photographic`, `Text` |
| `PageQualitativeResolution` | enum | Quality as a level instead of numbers. | Values: `Unknown`, `Default`, `Draft`, `High`, `Normal`, `Other` |
| `InputBin` | enum | Which paper tray to use. | Values: `Unknown`, `AutoSelect`, `Cassette`, `Tractor`, `AutoSheetFeeder`, `Manual` |
| `PageBorderless` | enum | Printing to the edge of the paper. | Values: `Unknown`, `Borderless`, `None` |
| `PageOrder` | enum | First page or last page first. | Values: `Unknown`, `Standard`, `Reverse` |
| `PagesPerSheetDirection` | enum | The order of several pages on one sheet. | Values: `Unknown`, `RightBottom`, `BottomRight`, `LeftBottom`, `BottomLeft`, `RightTop`, `TopRight`, `LeftTop`, `TopLeft` |
| `Stapling` | enum | Where to staple. | Values: `Unknown`, `SaddleStitch`, `StapleBottomLeft`, `StapleBottomRight`, `StapleDualLeft`, `StapleDualRight`, `StapleDualTop`, `StapleDualBottom`, `StapleTopLeft`, `StapleTopRight`, `None` |
| `PhotoPrintingIntent` | enum | The quality goal for photos. | Values: `Unknown`, `None`, `PhotoBest`, `PhotoDraft`, `PhotoStandard` |
| `DeviceFontSubstitution` | enum | Whether the printer may use its own fonts. | Values: `Unknown`, `Off`, `On` |
| `TrueTypeFontMode` | enum | How font shapes reach the printer. | Values: `Unknown`, `Automatic`, `DownloadAsOutlineFont`, `DownloadAsRasterFont`, `DownloadAsNativeTrueTypeFont`, `RenderAsBitmap` |
| `PrintTicketScope` | enum | Which part of a job a ticket applies to. | Values: `PageScope`, `DocumentScope`, `JobScope` |

Paper sizes use device-independent units.

<details>
<summary><code>PrintTicket</code> settings and their exceptions</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Collation`, `DeviceFontSubstitution`, `Duplexing`, `InputBin`, `OutputColor`, `OutputQuality`, `PageBorderless`, `PageMediaType`, `PageOrder`, `PageOrientation`, `PagesPerSheetDirection`, `PhotoPrintingIntent`, `Stapling`, `TrueTypeFontMode` | property | The enum of the same kind, or `null` | Each throws `ArgumentOutOfRangeException` for a value that its enum does not define. |
| `CopyCount`, `PagesPerSheet`, `PageScalingFactor` | property | `int?` | Each throws `ArgumentOutOfRangeException` for zero or less. |
| `PageMediaSize` | property | `PageMediaSize` | Throws `ArgumentOutOfRangeException` for an unknown name, a size of zero or less, or a missing name and size. |
| `PageResolution` | property | `PageResolution` | Throws `ArgumentOutOfRangeException` for an unknown quality, a value of zero or less, or a missing quality and numbers. |

</details>

<details>
<summary><code>PageMediaSizeName</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Unknown` | value | `0` | Not a named size. |
| `ISOA0` | value | `1` | ISO A0 paper. |
| `ISOA1` | value | `2` | ISO A1 paper. |
| `ISOA10` | value | `3` | ISO A10 paper. |
| `ISOA2` | value | `4` | ISO A2 paper. |
| `ISOA3` | value | `5` | ISO A3 paper. |
| `ISOA3Rotated` | value | `6` | ISO A3 paper, turned sideways. |
| `ISOA3Extra` | value | `7` | ISO A3 Extra paper. |
| `ISOA4` | value | `8` | ISO A4 paper. |
| `ISOA4Rotated` | value | `9` | ISO A4 paper, turned sideways. |
| `ISOA4Extra` | value | `10` | ISO A4 Extra paper. |
| `ISOA5` | value | `11` | ISO A5 paper. |
| `ISOA5Rotated` | value | `12` | ISO A5 paper, turned sideways. |
| `ISOA5Extra` | value | `13` | ISO A5 Extra paper. |
| `ISOA6` | value | `14` | ISO A6 paper. |
| `ISOA6Rotated` | value | `15` | ISO A6 paper, turned sideways. |
| `ISOA7` | value | `16` | ISO A7 paper. |
| `ISOA8` | value | `17` | ISO A8 paper. |
| `ISOA9` | value | `18` | ISO A9 paper. |
| `ISOB0` | value | `19` | ISO B0 paper. |
| `ISOB1` | value | `20` | ISO B1 paper. |
| `ISOB10` | value | `21` | ISO B10 paper. |
| `ISOB2` | value | `22` | ISO B2 paper. |
| `ISOB3` | value | `23` | ISO B3 paper. |
| `ISOB4` | value | `24` | ISO B4 paper. |
| `ISOB4Envelope` | value | `25` | ISO B4 envelope. |
| `ISOB5Envelope` | value | `26` | ISO B5 envelope. |
| `ISOB5Extra` | value | `27` | ISO B5 Extra paper. |
| `ISOB7` | value | `28` | ISO B7 paper. |
| `ISOB8` | value | `29` | ISO B8 paper. |
| `ISOB9` | value | `30` | ISO B9 paper. |
| `ISOC0` | value | `31` | ISO C0 paper. |
| `ISOC1` | value | `32` | ISO C1 paper. |
| `ISOC10` | value | `33` | ISO C10 paper. |
| `ISOC2` | value | `34` | ISO C2 paper. |
| `ISOC3` | value | `35` | ISO C3 paper. |
| `ISOC3Envelope` | value | `36` | ISO C3 envelope. |
| `ISOC4` | value | `37` | ISO C4 paper. |
| `ISOC4Envelope` | value | `38` | ISO C4 envelope. |
| `ISOC5` | value | `39` | ISO C5 paper. |
| `ISOC5Envelope` | value | `40` | ISO C5 envelope. |
| `ISOC6` | value | `41` | ISO C6 paper. |
| `ISOC6Envelope` | value | `42` | ISO C6 envelope. |
| `ISOC6C5Envelope` | value | `43` | ISO C6C5 envelope. |
| `ISOC7` | value | `44` | ISO C7 paper. |
| `ISOC8` | value | `45` | ISO C8 paper. |
| `ISOC9` | value | `46` | ISO C9 paper. |
| `ISODLEnvelope` | value | `47` | ISO DL envelope. |
| `ISODLEnvelopeRotated` | value | `48` | ISO DL envelope, turned sideways. |
| `ISOSRA3` | value | `49` | ISO SRA3 paper. |
| `JapanQuadrupleHagakiPostcard` | value | `50` | Japanese Quadruple Hagaki postcard. |
| `JISB0` | value | `51` | Japanese JIS B0 paper. |
| `JISB1` | value | `52` | Japanese JIS B1 paper. |
| `JISB10` | value | `53` | Japanese JIS B10 paper. |
| `JISB2` | value | `54` | Japanese JIS B2 paper. |
| `JISB3` | value | `55` | Japanese JIS B3 paper. |
| `JISB4` | value | `56` | Japanese JIS B4 paper. |
| `JISB4Rotated` | value | `57` | Japanese JIS B4 paper, turned sideways. |
| `JISB5` | value | `58` | Japanese JIS B5 paper. |
| `JISB5Rotated` | value | `59` | Japanese JIS B5 paper, turned sideways. |
| `JISB6` | value | `60` | Japanese JIS B6 paper. |
| `JISB6Rotated` | value | `61` | Japanese JIS B6 paper, turned sideways. |
| `JISB7` | value | `62` | Japanese JIS B7 paper. |
| `JISB8` | value | `63` | Japanese JIS B8 paper. |
| `JISB9` | value | `64` | Japanese JIS B9 paper. |
| `JapanChou3Envelope` | value | `65` | Japanese Chou 3 envelope. |
| `JapanChou3EnvelopeRotated` | value | `66` | Japanese Chou 3 envelope, turned sideways. |
| `JapanChou4Envelope` | value | `67` | Japanese Chou 4 envelope. |
| `JapanChou4EnvelopeRotated` | value | `68` | Japanese Chou 4 envelope, turned sideways. |
| `JapanHagakiPostcard` | value | `69` | Japanese Hagaki postcard. |
| `JapanHagakiPostcardRotated` | value | `70` | Japanese Hagaki postcard, turned sideways. |
| `JapanKaku2Envelope` | value | `71` | Japanese Kaku 2 envelope. |
| `JapanKaku2EnvelopeRotated` | value | `72` | Japanese Kaku 2 envelope, turned sideways. |
| `JapanKaku3Envelope` | value | `73` | Japanese Kaku 3 envelope. |
| `JapanKaku3EnvelopeRotated` | value | `74` | Japanese Kaku 3 envelope, turned sideways. |
| `JapanYou4Envelope` | value | `75` | Japanese You 4 envelope. |
| `NorthAmerica10x11` | value | `76` | North American 10x 11 paper. |
| `NorthAmerica10x14` | value | `77` | North American 10x 14 paper. |
| `NorthAmerica11x17` | value | `78` | North American 11x 17 paper. |
| `NorthAmerica9x11` | value | `79` | North American 9x 11 paper. |
| `NorthAmericaArchitectureASheet` | value | `80` | North American Architecture A Sheet paper. |
| `NorthAmericaArchitectureBSheet` | value | `81` | North American Architecture B Sheet paper. |
| `NorthAmericaArchitectureCSheet` | value | `82` | North American Architecture C Sheet paper. |
| `NorthAmericaArchitectureDSheet` | value | `83` | North American Architecture D Sheet paper. |
| `NorthAmericaArchitectureESheet` | value | `84` | North American Architecture E Sheet paper. |
| `NorthAmericaCSheet` | value | `85` | North American C Sheet paper. |
| `NorthAmericaDSheet` | value | `86` | North American D Sheet paper. |
| `NorthAmericaESheet` | value | `87` | North American E Sheet paper. |
| `NorthAmericaExecutive` | value | `88` | North American Executive paper. |
| `NorthAmericaGermanLegalFanfold` | value | `89` | North American German Legal Fanfold paper. |
| `NorthAmericaGermanStandardFanfold` | value | `90` | North American German Standard Fanfold paper. |
| `NorthAmericaLegal` | value | `91` | North American Legal paper. |
| `NorthAmericaLegalExtra` | value | `92` | North American Legal Extra paper. |
| `NorthAmericaLetter` | value | `93` | North American Letter paper. |
| `NorthAmericaLetterRotated` | value | `94` | North American Letter paper, turned sideways. |
| `NorthAmericaLetterExtra` | value | `95` | North American Letter Extra paper. |
| `NorthAmericaLetterPlus` | value | `96` | North American Letter Plus paper. |
| `NorthAmericaMonarchEnvelope` | value | `97` | North American Monarch envelope. |
| `NorthAmericaNote` | value | `98` | North American Note paper. |
| `NorthAmericaNumber10Envelope` | value | `99` | North American Number 10 envelope. |
| `NorthAmericaNumber10EnvelopeRotated` | value | `100` | North American Number 10 envelope, turned sideways. |
| `NorthAmericaNumber9Envelope` | value | `101` | North American Number 9 envelope. |
| `NorthAmericaNumber11Envelope` | value | `102` | North American Number 11 envelope. |
| `NorthAmericaNumber12Envelope` | value | `103` | North American Number 12 envelope. |
| `NorthAmericaNumber14Envelope` | value | `104` | North American Number 14 envelope. |
| `NorthAmericaPersonalEnvelope` | value | `105` | North American Personal envelope. |
| `NorthAmericaQuarto` | value | `106` | North American Quarto paper. |
| `NorthAmericaStatement` | value | `107` | North American Statement paper. |
| `NorthAmericaSuperA` | value | `108` | North American Super A paper. |
| `NorthAmericaSuperB` | value | `109` | North American Super B paper. |
| `NorthAmericaTabloid` | value | `110` | North American Tabloid paper. |
| `NorthAmericaTabloidExtra` | value | `111` | North American Tabloid Extra paper. |
| `OtherMetricA4Plus` | value | `112` | Metric A4 Plus paper. |
| `OtherMetricA3Plus` | value | `113` | Metric A3 Plus paper. |
| `OtherMetricFolio` | value | `114` | Metric Folio paper. |
| `OtherMetricInviteEnvelope` | value | `115` | Metric Invite envelope. |
| `OtherMetricItalianEnvelope` | value | `116` | Metric Italian envelope. |
| `PRC1Envelope` | value | `117` | Chinese (PRC) 1 envelope. |
| `PRC1EnvelopeRotated` | value | `118` | Chinese (PRC) 1 envelope, turned sideways. |
| `PRC10Envelope` | value | `119` | Chinese (PRC) 10 envelope. |
| `PRC10EnvelopeRotated` | value | `120` | Chinese (PRC) 10 envelope, turned sideways. |
| `PRC16K` | value | `121` | Chinese (PRC) 16K paper. |
| `PRC16KRotated` | value | `122` | Chinese (PRC) 16K paper, turned sideways. |
| `PRC2Envelope` | value | `123` | Chinese (PRC) 2 envelope. |
| `PRC2EnvelopeRotated` | value | `124` | Chinese (PRC) 2 envelope, turned sideways. |
| `PRC32K` | value | `125` | Chinese (PRC) 32K paper. |
| `PRC32KRotated` | value | `126` | Chinese (PRC) 32K paper, turned sideways. |
| `PRC32KBig` | value | `127` | Chinese (PRC) 32K Big paper. |
| `PRC3Envelope` | value | `128` | Chinese (PRC) 3 envelope. |
| `PRC3EnvelopeRotated` | value | `129` | Chinese (PRC) 3 envelope, turned sideways. |
| `PRC4Envelope` | value | `130` | Chinese (PRC) 4 envelope. |
| `PRC4EnvelopeRotated` | value | `131` | Chinese (PRC) 4 envelope, turned sideways. |
| `PRC5Envelope` | value | `132` | Chinese (PRC) 5 envelope. |
| `PRC5EnvelopeRotated` | value | `133` | Chinese (PRC) 5 envelope, turned sideways. |
| `PRC6Envelope` | value | `134` | Chinese (PRC) 6 envelope. |
| `PRC6EnvelopeRotated` | value | `135` | Chinese (PRC) 6 envelope, turned sideways. |
| `PRC7Envelope` | value | `136` | Chinese (PRC) 7 envelope. |
| `PRC7EnvelopeRotated` | value | `137` | Chinese (PRC) 7 envelope, turned sideways. |
| `PRC8Envelope` | value | `138` | Chinese (PRC) 8 envelope. |
| `PRC8EnvelopeRotated` | value | `139` | Chinese (PRC) 8 envelope, turned sideways. |
| `PRC9Envelope` | value | `140` | Chinese (PRC) 9 envelope. |
| `PRC9EnvelopeRotated` | value | `141` | Chinese (PRC) 9 envelope, turned sideways. |
| `Roll04Inch` | value | `142` | A paper roll 4 inches wide. |
| `Roll06Inch` | value | `143` | A paper roll 6 inches wide. |
| `Roll08Inch` | value | `144` | A paper roll 8 inches wide. |
| `Roll12Inch` | value | `145` | A paper roll 12 inches wide. |
| `Roll15Inch` | value | `146` | A paper roll 15 inches wide. |
| `Roll18Inch` | value | `147` | A paper roll 18 inches wide. |
| `Roll22Inch` | value | `148` | A paper roll 22 inches wide. |
| `Roll24Inch` | value | `149` | A paper roll 24 inches wide. |
| `Roll30Inch` | value | `150` | A paper roll 30 inches wide. |
| `Roll36Inch` | value | `151` | A paper roll 36 inches wide. |
| `Roll54Inch` | value | `152` | A paper roll 54 inches wide. |
| `JapanDoubleHagakiPostcard` | value | `153` | Japanese Double Hagaki postcard. |
| `JapanDoubleHagakiPostcardRotated` | value | `154` | Japanese Double Hagaki postcard, turned sideways. |
| `JapanLPhoto` | value | `155` | Japanese L photo paper. |
| `Japan2LPhoto` | value | `156` | Japanese 2L photo paper. |
| `JapanYou1Envelope` | value | `157` | Japanese You 1 envelope. |
| `JapanYou2Envelope` | value | `158` | Japanese You 2 envelope. |
| `JapanYou3Envelope` | value | `159` | Japanese You 3 envelope. |
| `JapanYou4EnvelopeRotated` | value | `160` | Japanese You 4 envelope, turned sideways. |
| `JapanYou6Envelope` | value | `161` | Japanese You 6 envelope. |
| `JapanYou6EnvelopeRotated` | value | `162` | Japanese You 6 envelope, turned sideways. |
| `NorthAmerica4x6` | value | `163` | North American 4x 6 paper. |
| `NorthAmerica4x8` | value | `164` | North American 4x 8 paper. |
| `NorthAmerica5x7` | value | `165` | North American 5x 7 paper. |
| `NorthAmerica8x10` | value | `166` | North American 8x 10 paper. |
| `NorthAmerica10x12` | value | `167` | North American 10x 12 paper. |
| `NorthAmerica14x17` | value | `168` | North American 14x 17 paper. |
| `BusinessCard` | value | `169` | Business Card paper. |
| `CreditCard` | value | `170` | Credit Card paper. |

</details>

<details>
<summary><code>PageMediaType</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Unknown` | value | `0` | Not known. |
| `AutoSelect` | value | `1` | The printer chooses. |
| `Archival` | value | `2` | Long-lasting paper. |
| `BackPrintFilm` | value | `3` | Film printed on the back. |
| `Bond` | value | `4` | Strong writing paper. |
| `CardStock` | value | `5` | Thick card. |
| `Continuous` | value | `6` | Continuous paper. |
| `EnvelopePlain` | value | `7` | A plain envelope. |
| `EnvelopeWindow` | value | `8` | A window envelope. |
| `Fabric` | value | `9` | Cloth. |
| `HighResolution` | value | `10` | Paper for fine detail. |
| `Label` | value | `11` | Labels. |
| `MultiLayerForm` | value | `12` | A form in layers. |
| `MultiPartForm` | value | `13` | A form in parts. |
| `Photographic` | value | `14` | Photo paper. |
| `PhotographicFilm` | value | `15` | Photo film. |
| `PhotographicGlossy` | value | `16` | Glossy photo paper. |
| `PhotographicHighGloss` | value | `17` | High gloss photo paper. |
| `PhotographicMatte` | value | `18` | Matte photo paper. |
| `PhotographicSatin` | value | `19` | Satin photo paper. |
| `PhotographicSemiGloss` | value | `20` | Semi-gloss photo paper. |
| `Plain` | value | `21` | Plain paper. |
| `Screen` | value | `22` | Screen paper. |
| `ScreenPaged` | value | `23` | Screen paper with pages. |
| `Stationery` | value | `24` | Letterhead paper. |
| `TabStockFull` | value | `25` | Full tab sheets. |
| `TabStockPreCut` | value | `26` | Pre-cut tab sheets. |
| `Transparency` | value | `27` | Clear sheets. |
| `TShirtTransfer` | value | `28` | T-shirt transfer paper. |
| `None` | value | `29` | No paper kind. |

</details>

## Printer capabilities

A capability is something a printer is able to do. Check capabilities before you show choices to the user. A printer can ignore a setting it does not support.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `PrintCapabilities` | class | The list of settings a printer offers. | `PageMediaSizeCapability`, `DuplexingCapability`, `MaxCopyCount`, `PageImageableArea`, `OrientedPageMediaWidth` |
| `PageImageableArea` | class | The part of a page the printer can draw on. | `OriginWidth`, `OriginHeight`, `ExtentWidth`, `ExtentHeight` |
| `PageScalingFactorRange` | class | The smallest and largest scaling the printer allows. | `MinimumScale`, `MaximumScale` |
| `ValidationResult` | struct | A ticket after the printer checked it. | `ValidatedPrintTicket`, `ConflictStatus` |
| `ConflictStatus` | enum | Whether the printer had to change your choices. | Values: `NoConflict`, `ConflictResolved` |

<details>
<summary><code>PrintCapabilities</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `PageMediaSizeCapability` | property | `ReadOnlyCollection<PageMediaSize>`, get | The paper sizes. |
| `PageMediaTypeCapability` | property | `ReadOnlyCollection<PageMediaType>`, get | The paper kinds. |
| `PageOrientationCapability` | property | `ReadOnlyCollection<PageOrientation>`, get | The page directions. |
| `PageResolutionCapability` | property | `ReadOnlyCollection<PageResolution>`, get | The resolutions. |
| `PagesPerSheetCapability` | property | `ReadOnlyCollection<int>`, get | The pages-per-sheet numbers. |
| `PagesPerSheetDirectionCapability` | property | `ReadOnlyCollection<PagesPerSheetDirection>`, get | The orders of pages on a sheet. |
| `DuplexingCapability` | property | `ReadOnlyCollection<Duplexing>`, get | The one-sided and two-sided choices. |
| `CollationCapability` | property | `ReadOnlyCollection<Collation>`, get | The collation choices. |
| `OutputColorCapability` | property | `ReadOnlyCollection<OutputColor>`, get | The color choices. |
| `OutputQualityCapability` | property | `ReadOnlyCollection<OutputQuality>`, get | The quality choices. |
| `InputBinCapability` | property | `ReadOnlyCollection<InputBin>`, get | The paper trays. |
| `StaplingCapability` | property | `ReadOnlyCollection<Stapling>`, get | The staple places. |
| `PageOrderCapability` | property | `ReadOnlyCollection<PageOrder>`, get | The page orders. |
| `PageBorderlessCapability` | property | `ReadOnlyCollection<PageBorderless>`, get | The borderless choices. |
| `PhotoPrintingIntentCapability` | property | `ReadOnlyCollection<PhotoPrintingIntent>`, get | The photo quality choices. |
| `DeviceFontSubstitutionCapability` | property | `ReadOnlyCollection<DeviceFontSubstitution>`, get | The font substitution choices. |
| `TrueTypeFontModeCapability` | property | `ReadOnlyCollection<TrueTypeFontMode>`, get | The font sending modes. |
| `MaxCopyCount` | property | `int?`, get | The most copies, or `null`. |
| `PageImageableArea` | property | `PageImageableArea`, get | The area the printer can draw on, or `null`. |
| `PageScalingFactorRange` | property | `PageScalingFactorRange`, get | The scaling limits, or `null`. |
| `OrientedPageMediaWidth` | property | `double?`, get | The page width after orientation, or `null`. |
| `OrientedPageMediaHeight` | property | `double?`, get | The page height after orientation, or `null`. |

</details>

`MergeAndValidatePrintTicket` merges two tickets and returns a `ValidationResult`.

```csharp
using System.Printing;

using var server = new LocalPrintServer();
var queue = server.DefaultPrintQueue;
var capabilities = queue.GetPrintCapabilities();
var canPrintBothSides = capabilities.DuplexingCapability.Contains(Duplexing.TwoSidedLongEdge);
```

## Converting to Windows driver settings

A DEVMODE is the structure that Windows printer drivers keep settings in. These types are in `System.Printing.Interop`.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `PrintTicketConverter` | class | Changes a print ticket into a DEVMODE and back. | `ConvertPrintTicketToDevMode`, `ConvertDevModeToPrintTicket`, `MaxPrintSchemaVersion`, `Dispose` |
| `BaseDevModeType` | enum | Which defaults a new DEVMODE starts from. | Values: `UserDefault`, `PrinterDefault` |

<details>
<summary><code>PrintTicketConverter</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `PrintTicketConverter` | constructor | `(string deviceName, int clientPrintSchemaVersion)` | Throws `ArgumentOutOfRangeException` when the version is below `1` or above `MaxPrintSchemaVersion`. |
| `ConvertPrintTicketToDevMode` | method | `(PrintTicket printTicket, BaseDevModeType baseType)`<br>`(PrintTicket printTicket, BaseDevModeType baseType, PrintTicketScope scope)` | Throws `ArgumentOutOfRangeException` for an unknown value, `ObjectDisposedException` after `Dispose`, and `InvalidOperationException` on another thread. |
| `ConvertDevModeToPrintTicket` | method | `(byte[] devMode)`<br>`(byte[] devMode, PrintTicketScope scope)` | Throws `ArgumentOutOfRangeException` for an unknown scope, `ObjectDisposedException` after `Dispose`, and `InvalidOperationException` on another thread. |

</details>

> [!IMPORTANT]
> **Limit: no drivers outside Windows.** On Windows, RPF uses the Windows print ticket provider. Elsewhere it converts only the public part of a DEVMODE, without asking a driver.

## Errors

These exceptions report printing failures. Catch `PrintSystemException` to catch all of them.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `PrintSystemException` | class | The base of all print system errors. | `Message` |
| `PrintServerException` | class | A print server operation failed. | `ServerName` |
| `PrintQueueException` | class | A print queue operation failed. | `PrinterName` |
| `PrintJobException` | class | A print job failed. | `JobId`, `JobName`, `PrintQueueName` |
| `PrintingCanceledException` | class | The job was canceled while data was being sent. | `JobId`, `JobName` |
| `PrintingNotSupportedException` | class | The computer lacks the Windows print ticket service. | `Message` |
| `PrintCommitAttributesException` | class | Some settings could not be saved by `Commit`. | `CommittedAttributesCollection`, `FailedAttributesCollection`, `PrintObjectName` |

## Named properties

A named property is a name together with a value, such as `ShareName` and its text. You use these types to set up new printers and to read every setting of an object through `PropertiesCollection`. Most apps use the normal properties of `PrintQueue` and `PrintServer`. These types are in `System.Printing.IndexedProperties`.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `PrintProperty` | class | The base of all named properties. | `Name`, `Value`, `Dispose`. Protected: `InternalDispose`, `IsDisposed`, `IsInitialized` |
| `PrintPropertyDictionary` | class | A set of named properties, looked up by name. | `Add`, `GetProperty`, `SetProperty` |

`PrintPropertyDictionary.SetProperty` throws `ArgumentException` when the dictionary holds no property of that name.

Each class below holds one kind of value. Each has `Name` and `Value`.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `PrintBooleanProperty` | class | Holds a `bool`. | `Value` |
| `PrintByteArrayProperty` | class | Holds a `byte[]`. | `Value` |
| `PrintDateTimeProperty` | class | Holds a date and time. | `Value` |
| `PrintInt32Property` | class | Holds an `int`. | `Value` |
| `PrintStringProperty` | class | Holds a `string`. | `Value` |
| `PrintStreamProperty` | class | Holds a `Stream`. | `Value` |
| `PrintSystemTypeProperty` | class | Holds a .NET `Type`. | `Value` |
| `PrintThreadPriorityProperty` | class | Holds a thread priority. | `Value` |
| `PrintDriverProperty` | class | Holds a `PrintDriver`. | `Value` |
| `PrintPortProperty` | class | Holds a `PrintPort`. | `Value` |
| `PrintProcessorProperty` | class | Holds a `PrintProcessor`. | `Value` |
| `PrintQueueProperty` | class | Holds a `PrintQueue`. | `Value` |
| `PrintServerProperty` | class | Holds a `PrintServer`. | `Value` |
| `PrintTicketProperty` | class | Holds a `PrintTicket`. | `Value` |
| `PrintJobPriorityProperty` | class | Holds a `PrintJobPriority`. | `Value` |
| `PrintJobStatusProperty` | class | Holds a `PrintJobStatus`. | `Value` |
| `PrintQueueAttributeProperty` | class | Holds `PrintQueueAttributes`. | `Value` |
| `PrintQueueStatusProperty` | class | Holds a `PrintQueueStatus`. | `Value` |
| `PrintServerLoggingProperty` | class | Holds `PrintServerEventLoggingTypes`. | `Value` |

## Names, flags and options

These enums and small classes are inputs to the methods above.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `EnumeratedPrintQueueTypes` | enum | Filters which printers `GetPrintQueues` lists. Values can be combined. | See the values below. |
| `PrintQueueAttributes` | enum | Settings of a queue. Values can be combined. | Values: `None`, `Queued`, `Direct`, `Shared`, `Hidden`, `EnableDevQuery`, `KeepPrintedJobs`, `ScheduleCompletedJobsFirst`, `EnableBidi`, `RawOnly`, `Published` |
| `PrintQueueStatus` | enum | The state of a printer. Values can be combined. | See the values below. |
| `PrintQueueIndexedProperty` | enum | Names the queue settings to load when you open a queue. | See the values below. |
| `PrintServerIndexedProperty` | enum | Names the server settings to load. | Values: `DefaultSpoolDirectory`, `PortThreadPriority`, `DefaultPortThreadPriority`, `SchedulerPriority`, `DefaultSchedulerPriority`, `BeepEnabled`, `NetPopup`, `EventLog`, `MajorVersion`, `MinorVersion`, `RestartJobOnPoolTimeout`, `RestartJobOnPoolEnabled` |
| `LocalPrintServerIndexedProperty` | enum | Names the local server settings to load. | See the values below. |
| `PrintQueueStringProperty` | class | One text setting to give a new printer. | `Name`, `Type` |
| `PrintQueueStringPropertyType` | enum | Which text setting a `PrintQueueStringProperty` sets. | Values: `Location`, `Comment`, `ShareName` |
| `PrintSystemDesiredAccess` | enum | The rights you ask for when you open a server or queue. | Values: `None`, `AdministrateServer`, `EnumerateServer`, `UsePrinter`, `AdministratePrinter` |
| `PrintSystemObjectLoadMode` | enum | Whether to read settings when an object opens. | Values: `None`, `LoadUninitialized`, `LoadInitialized` |
| `PrintServerEventLoggingTypes` | enum | Which events a server writes to its log. | Values: `None`, `LogPrintingSuccessEvents`, `LogPrintingErrorEvents`, `LogPrintingWarningEvents`, `LogPrintingInformationEvents`, `LogAllPrintingEvents` |

<details>
<summary><code>EnumeratedPrintQueueTypes</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Local` | value | `64` | Printers of this computer. |
| `Shared` | value | `8` | Shared printers. |
| `Connections` | value | `16` | Connected network printers. |
| `TerminalServer` | value | `32768` | Printers of a remote desktop session. |
| `Fax` | value | `16384` | Fax printers. |
| `KeepPrintedJobs` | value | `256` | Printers that keep printed jobs. |
| `EnableBidi` | value | `2048` | Printers with two-way status. |
| `RawOnly` | value | `4096` | Printers that take raw data only. |
| `WorkOffline` | value | `1024` | Printers set to work offline. |
| `PublishedInDirectoryServices` | value | `8192` | Printers listed in the directory. |
| `DirectPrinting` | value | `2` | Printers that print without spooling. |
| `Queued` | value | `1` | Printers that spool jobs. |
| `PushedUserConnection` | value | `131072` | Connections pushed for a user. |
| `PushedMachineConnection` | value | `262144` | Connections pushed for the computer. |
| `EnableDevQuery` | value | `128` | Printers that check jobs first. |

</details>

<details>
<summary><code>PrintQueueStatus</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `None` | value | `0` | Ready. |
| `Paused` | value | `1` | Paused. |
| `Error` | value | `2` | Has an error. |
| `PendingDeletion` | value | `4` | Waiting to be removed. |
| `PaperJam` | value | `8` | Paper is stuck. |
| `PaperOut` | value | `16` | No paper. |
| `ManualFeed` | value | `32` | Needs hand-fed paper. |
| `PaperProblem` | value | `64` | A paper fault. |
| `Offline` | value | `128` | Not connected. |
| `IOActive` | value | `256` | Sending or receiving. |
| `Busy` | value | `512` | Busy. |
| `Printing` | value | `1024` | Printing. |
| `OutputBinFull` | value | `2048` | The output tray is full. |
| `NotAvailable` | value | `4096` | Cannot be used. |
| `Waiting` | value | `8192` | Waiting. |
| `Processing` | value | `16384` | Preparing a job. |
| `Initializing` | value | `32768` | Starting up. |
| `WarmingUp` | value | `65536` | Warming up. |
| `TonerLow` | value | `131072` | Toner is low. |
| `NoToner` | value | `262144` | Toner is empty. |
| `PagePunt` | value | `524288` | A page could not print. |
| `UserIntervention` | value | `1048576` | Someone must act. |
| `OutOfMemory` | value | `2097152` | Out of memory. |
| `DoorOpen` | value | `4194304` | A door is open. |
| `ServerUnknown` | value | `8388608` | The server state is unknown. |
| `PowerSave` | value | `16777216` | Saving power. |

</details>

<details>
<summary><code>PrintQueueIndexedProperty</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Name` | value | `0` | Load the name. |
| `ShareName` | value | `1` | Load the share name. |
| `Comment` | value | `2` | Load the note. |
| `Location` | value | `3` | Load the place. |
| `Description` | value | `4` | Load the description. |
| `Priority` | value | `5` | Load the priority. |
| `DefaultPriority` | value | `6` | Load the default priority. |
| `StartTimeOfDay` | value | `7` | Load the start time. |
| `UntilTimeOfDay` | value | `8` | Load the end time. |
| `AveragePagesPerMinute` | value | `9` | Load the speed. |
| `NumberOfJobs` | value | `10` | Load the job count. |
| `QueueAttributes` | value | `11` | Load the attributes. |
| `QueueDriver` | value | `12` | Load the driver. |
| `QueuePort` | value | `13` | Load the port. |
| `QueuePrintProcessor` | value | `14` | Load the print processor. |
| `HostingPrintServer` | value | `15` | Load the server. |
| `QueueStatus` | value | `16` | Load the state. |
| `SeparatorFile` | value | `17` | Load the separator file. |
| `UserPrintTicket` | value | `18` | Load the user ticket. |
| `DefaultPrintTicket` | value | `19` | Load the default ticket. |

</details>

<details>
<summary><code>LocalPrintServerIndexedProperty</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `DefaultSpoolDirectory` | value | `0` | Load the spool folder. |
| `PortThreadPriority` | value | `1` | Load the port priority. |
| `DefaultPortThreadPriority` | value | `2` | Load the default port priority. |
| `SchedulerPriority` | value | `3` | Load the scheduler priority. |
| `DefaultSchedulerPriority` | value | `4` | Load the default scheduler priority. |
| `BeepEnabled` | value | `5` | Load the beep setting. |
| `NetPopup` | value | `6` | Load the message setting. |
| `EventLog` | value | `7` | Load the event log setting. |
| `MajorVersion` | value | `8` | Load the major version. |
| `MinorVersion` | value | `9` | Load the minor version. |
| `RestartJobOnPoolTimeout` | value | `10` | Load the pool restart wait. |
| `RestartJobOnPoolEnabled` | value | `11` | Load the pool restart switch. |
| `DefaultPrintQueue` | value | `12` | Load the default printer. |

</details>

## Change notices

These types describe changes to print system objects. Most apps never create them.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `PrintSystemObjectPropertyChangedEventArgs` | class | Names one setting that changed. | `PropertyName`, `Dispose` |
| `PrintSystemObjectPropertiesChangedEventArgs` | class | Names several settings that changed. | `PropertiesNames`, `Dispose` |

## See also

- [Printing](../documents/printing.md)
- [PrintDialog](../controls/print-dialog.md)
- [System.Windows.Xps](system-windows-xps.md)
