// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationClient/System/Windows/Automation/CacheRequest.cs.
namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Specifies the properties, patterns and tree parts that are read in one go and stored with the elements that are returned.</summary>
public sealed class CacheRequest
{
    /// <summary>The request in force on a thread when none was pushed.</summary>
    private static readonly CacheRequest DefaultRequest = new();

    /// <summary>The requests pushed on this thread, the one in force on top.</summary>
    [ThreadStatic]
    private static Stack<CacheRequest> _threadStack;

    /// <summary>Serializes changes of this request.</summary>
    private readonly Lock _instanceLock = new();

    /// <summary>The properties to cache.</summary>
    private readonly List<AutomationProperty> _properties;

    /// <summary>The patterns to cache.</summary>
    private readonly List<AutomationPattern> _patterns;

    /// <summary>The view of the tree that children are cached in.</summary>
    private Condition _viewCondition;

    /// <summary>The part of the tree to cache.</summary>
    private TreeScope _scope;

    /// <summary>Whether the elements keep a reference to the user interface element.</summary>
    private AutomationElementMode _mode;

    /// <summary>The number of threads that have the request pushed.</summary>
    private int _refCount;

    /// <summary>Initializes a new instance of the <see cref="CacheRequest"/> class.</summary>
    public CacheRequest()
    {
        _viewCondition = Automation.ControlViewCondition;
        _scope = TreeScope.Element;
        _properties = [AutomationElement.RuntimeIdProperty];
        _patterns = [];
        _mode = AutomationElementMode.Full;
    }

    /// <summary>Initializes a new instance of the <see cref="CacheRequest"/> class as a copy.</summary>
    /// <param name="source">The request to copy.</param>
    private CacheRequest(CacheRequest source)
    {
        _viewCondition = source._viewCondition;
        _scope = source._scope;
        _properties = [.. source._properties];
        _patterns = [.. source._patterns];
        _mode = source._mode;
    }

    /// <summary>Gets the request in force on this thread: the one pushed last, or the default request.</summary>
    public static CacheRequest Current => _threadStack is { Count: > 0 } stack ? stack.Peek() : DefaultRequest;

    /// <summary>Gets or sets whether elements keep a reference to the user interface element.</summary>
    public AutomationElementMode AutomationElementMode
    {
        get => _mode;
        set
        {
            lock (_instanceLock)
            {
                CheckAccess();
                _mode = value;
            }
        }
    }

    /// <summary>Gets or sets the view of the tree that children are cached in.</summary>
    public Condition TreeFilter
    {
        get => _viewCondition;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            lock (_instanceLock)
            {
                CheckAccess();
                _viewCondition = value;
            }
        }
    }

    /// <summary>Gets or sets the part of the tree to cache: the element, its children, its descendants.</summary>
    public TreeScope TreeScope
    {
        get => _scope;
        set
        {
            if (value == 0)
            {
                throw new ArgumentException("The scope needs at least one member.", nameof(value));
            }

            if ((value & ~TreeScope.Subtree) != 0)
            {
                throw new ArgumentException("The scope can only combine Element, Children and Descendants.", nameof(value));
            }

            lock (_instanceLock)
            {
                CheckAccess();
                _scope = value;
            }
        }
    }

    /// <summary>Gets the properties to cache.</summary>
    internal List<AutomationProperty> RequestedProperties => _properties;

    /// <summary>Gets the patterns to cache.</summary>
    internal List<AutomationPattern> RequestedPatterns => _patterns;

    /// <summary>Pushes the request on the stack of this thread and returns a handle that pops it.</summary>
    /// <returns>The handle; dispose it to pop the request.</returns>
    public IDisposable Activate()
    {
        Push();
        return new Activation(this);
    }

    /// <summary>Adds a pattern to cache.</summary>
    /// <param name="pattern">The pattern.</param>
    public void Add(AutomationPattern pattern)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        lock (_instanceLock)
        {
            CheckAccess();
            if (!_patterns.Contains(pattern))
            {
                _patterns.Add(pattern);
            }
        }
    }

    /// <summary>Adds a property to cache.</summary>
    /// <param name="property">The property.</param>
    public void Add(AutomationProperty property)
    {
        ArgumentNullException.ThrowIfNull(property);
        lock (_instanceLock)
        {
            CheckAccess();
            if (!_properties.Contains(property))
            {
                _properties.Add(property);
            }
        }
    }

    /// <summary>Creates a copy of the request that can be changed.</summary>
    /// <returns>The copy.</returns>
    public CacheRequest Clone() => new(this);

    /// <summary>Pops the request, which must be the one pushed last on this thread.</summary>
    public void Pop()
    {
        if (_threadStack is not { Count: > 0 } stack || !ReferenceEquals(stack.Peek(), this))
        {
            throw new InvalidOperationException("Only the request pushed last can be popped.");
        }

        _ = stack.Pop();
        lock (_instanceLock)
        {
            _refCount--;
        }
    }

    /// <summary>Pushes the request on the stack of this thread, which makes it the current one and read only.</summary>
    public void Push()
    {
        _threadStack ??= new();
        _threadStack.Push(this);
        lock (_instanceLock)
        {
            _refCount++;
        }
    }

    /// <summary>Throws when the request cannot be changed because it is pushed or is the default request.</summary>
    private void CheckAccess()
    {
        if (_refCount == 0 && !ReferenceEquals(this, DefaultRequest))
        {
            return;
        }

        throw new InvalidOperationException("The request cannot be changed while it is active.");
    }

    /// <summary>Pops a request when disposed.</summary>
    private sealed class Activation : IDisposable
    {
        /// <summary>The request, or null once popped.</summary>
        private CacheRequest _request;

        /// <summary>Initializes a new instance of the <see cref="Activation"/> class.</summary>
        /// <param name="request">The pushed request.</param>
        internal Activation(CacheRequest request) => _request = request;

        /// <inheritdoc/>
        public void Dispose()
        {
            var request = _request;
            _request = null;
            request?.Pop();
        }
    }
}
