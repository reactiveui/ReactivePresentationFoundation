# Framework element initialization and ambient resources

Portable FrameworkElement exposes `ISupportInitialize` batching, automatic completion at supported retained attachment and layout boundaries, a one-time ordinary `Initialized` event, `IsInitialized`, the real `IFrameworkInputElement` name contract and a scoped `IQueryAmbient` Resources query. These are independently authored partial contracts. The supported behavior is described below; these contracts do not establish full Windows WPF compatibility.

Configure each element between BeginInit and EndInit on its owning dispatcher thread. EndInit commits initialized state before calling the virtual OnInitialized hook and event handlers:

```csharp
using System.ComponentModel;
using System.Windows.Controls;

var panel = new StackPanel();
var label = new TextBlock();
((ISupportInitialize)panel).BeginInit();
((ISupportInitialize)label).BeginInit();
label.Name = "Status";
label.Text = "Ready";
panel.Children.Add(label);
((ISupportInitialize)label).EndInit();
((ISupportInitialize)panel).EndInit();
```

The generated portable XAML brackets supported objects through their actual ISupportInitialize implementations. Attributes, resources and child construction precede that object's EndInit; nested objects complete before their containing object. Initialized markup uses the ordinary EventHandler signature, with EventArgs rather than routed-event arguments. Template factories bracket each fresh instance independently. InitializeComponent retains its existing reentry/idempotence guard.

Initialization does not mean that layout, Loaded, all bindings or the entire parent tree are ready. Compiled attached-tree assignments still run at their existing deferred position; a child may receive Initialized before it has been attached to its parent, and a template's item/owner context can be assigned after its factory returns. Use Loaded or the appropriate binding/template contract for those later states.

For ordinary C# construction, attaching an unbracketed child through Panel.Children, Border.Child or ContentControl's realized content completes that child after its owning fields and collection/visual membership are committed. The containing root completes at its first Measure or Arrange; Window.Show uses that real layout path before acquiring its host. Collapsed elements also complete even though their layout skips content measurement. Existing eligible retained descendants complete before their containing element. A still-open BeginInit batch defers that element's own completion until EndInit; layout does not consume a caller's open batch. An explicit batch is not a new barrier for existing Loaded scheduling.

Panel collection insertion, replacement, removal and clear now publish both retained structures before callbacks. Invalid owner, already-parented child, cycle or index rejects before changing collection membership. Callback failures occur after a successful structural commit: ownership stays coherent, independent notification phases continue, and the first original error propagates. Clear snapshots its original children, so reentrant additions survive; captured parent revisions suppress stale notifications after detach/reattach. Initialized handlers can remove or reparent the committed child without the outer operation restoring stale state. This callback-error policy is independently authored; it is not a claim of Windows WPF callback-error equivalence.

Low-level protected Visual attachment and custom owner construction are not automatic attachment boundaries. Their retained children receive the layout fallback when their owner needs layout, including dirty collapsed layout. A successful retained-child mutation invalidates the owner’s measure state; an initialized owner can therefore complete newly eligible descendants during its next layout pass. Children created lazily by templates need not precede their already initialized parent. Initialization is once per object and does not repeat on detach, reattach or later layout. Deferred Unloaded and shutdown remain separate lifetime contracts.

EndInit without an open batch throws. The independent partial policy rejects a nested BeginInit, allows later non-nested batches without resetting IsInitialized or raising the first event again, and commits state before callbacks so a callback can begin another batch without recursive initialization notification. A thrown callback remains observable and does not reset initialized state. Ordinary multicast-event failure semantics apply: this is not a mandatory cleanup event that promises delivery to every handler after one throws.

BeginInit, EndInit, IsInitialized, initialized-event subscription and ambient queries require the owner thread. The IFrameworkInputElement Name getter and setter use the existing dispatcher-owned namescope path. Declaring this interface does not complete the inherited IInputElement mouse/stylus surface or establish native input parity.

For ambient resources, query the actual interface:

```csharp
using System.Windows;
using System.Windows.Markup;

var element = new FrameworkElement();
var ambient = (IQueryAmbient)element;
var empty = ambient.IsAmbientPropertyAvailable(nameof(FrameworkElement.Resources));
element.Resources.Add("Caption", "Ready");
var available = ambient.IsAmbientPropertyAvailable(nameof(FrameworkElement.Resources));
```

The supported Resources scope is available when this element has local entries or merged dictionary declarations. Empty local scope is unavailable; ancestor/application lookup remains the existing TryFindResource behavior and is not presented as a local ambient scope. Property matching is ordinal and exact. Unsupported names, including Style, and null names return false. The public AmbientAttribute marks FrameworkElement.Resources, and Initialized carries EditorBrowsableState.Advanced metadata. The query implements only the scoped Resources policy described here; it does not provide complete WPF ambient-property dispatch or a generic XAML object reader.

The test suite covers explicit state, order, reentry, callback failures and foreign-owner rejection; committed attachment, layout and collection coherence; ambient metadata; and compiled ordinary elements, templates, MediaElement and Viewport3D. See the [validation record](validation/framework-initialization/README.md) and [allocation observations](framework-initialization-allocation.md) for their recorded source and execution scope. Windows and macOS validation is not available locally.

Three additional fresh-process runs measured the final source after metadata, the cached-layout guard and the protected Visual callback repair. They preserved the earlier optimized allocations, with all 4,096 inserted children observed initialized. Cached-layout samples ranged from 6.95 to 7.88 ms on the recorded Linux .NET 10 host; these separate small batches describe timing variability. See [final allocation evidence](framework-initialization-final-allocation.md) for the exact twelve-run comparison and hash receipts. The earlier nine-run package retains its original scope.

The final .NET 10 initialization runtime also passed separately composed, unchanged real native clock and six-phase CPU Skia probes with the current native media library. [Native validation](validation/framework-initialization/final-native-media/README.md) retains exact loaded identities, actor/decoder retirement and held-frame lifetime checks alongside the original reports and raster images. These observations do not establish device audio, hardware rendering, platform or WPF parity.
