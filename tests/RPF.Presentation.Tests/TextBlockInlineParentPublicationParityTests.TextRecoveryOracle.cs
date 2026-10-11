// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Contains native interrupted-attachment text-edit traces.</summary>
public sealed partial class TextBlockInlineParentPublicationParityTests
{
    /// <summary>The native RecoveryRunSet trace.</summary>
    private const string RecoveryRunSet = """
        before: host=[] itemParent=null contains=False count=0 run=[S] runParent=null range=unset
        1 host: host=[S] itemParent=null contains=True count=1 run=[S] runParent=null range=unset
        caught=InvalidOperationException/True
        after-failure: host=[S] itemParent=null contains=True count=1 run=[S] runParent=null range=[S]/1/2 saved=1/2 identity=True/True
        post-enter set
        2 run: host=[S] itemParent=null contains=True count=1 run=[] runParent=null range=[]/1/1 saved=1/1 identity=True/False
        3 host: host=[] itemParent=null contains=True count=1 run=[] runParent=null range=[]/1/1 saved=1/1 identity=True/False
        4 host: host=[Q] itemParent=null contains=True count=1 run=[] runParent=null range=[]/1/1 saved=1/2 identity=True/False
        5 run: host=[Q] itemParent=null contains=True count=1 run=[Q] runParent=null range=[]/1/1 saved=1/2 identity=True/False
        6 run: host=[Q] itemParent=null contains=True count=1 run=[Q] runParent=null range=[]/1/1 saved=1/2 identity=True/False
        post-returned
        post-after: host=[Q] itemParent=null contains=True count=1 run=[Q] runParent=null range=[]/1/1 saved=1/2 identity=True/False
        """;

    /// <summary>The native RecoveryRunEmpty trace.</summary>
    private const string RecoveryRunEmpty = """
        before: host=[] itemParent=null contains=False count=0 run=[S] runParent=null range=unset
        1 host: host=[S] itemParent=null contains=True count=1 run=[S] runParent=null range=unset
        caught=InvalidOperationException/True
        after-failure: host=[S] itemParent=null contains=True count=1 run=[S] runParent=null range=[S]/1/2 saved=1/2 identity=True/True
        post-enter empty
        2 run: host=[S] itemParent=null contains=True count=1 run=[] runParent=null range=[]/1/1 saved=1/1 identity=True/False
        3 host: host=[] itemParent=null contains=True count=1 run=[] runParent=null range=[]/1/1 saved=1/1 identity=True/False
        4 run: host=[] itemParent=null contains=True count=1 run=[] runParent=null range=[]/1/1 saved=1/1 identity=True/False
        post-returned
        post-after: host=[] itemParent=null contains=True count=1 run=[] runParent=null range=[]/1/1 saved=1/1 identity=True/False
        """;

    /// <summary>The native RecoveryRunInsert trace.</summary>
    private const string RecoveryRunInsert = """
        before: host=[] itemParent=null contains=False count=0 run=[S] runParent=null range=unset
        1 host: host=[S] itemParent=null contains=True count=1 run=[S] runParent=null range=unset
        caught=InvalidOperationException/True
        after-failure: host=[S] itemParent=null contains=True count=1 run=[S] runParent=null range=[S]/1/2 saved=1/2 identity=True/True
        post-enter insert
        2 host: host=[QS] itemParent=null contains=True count=1 run=[S] runParent=null range=[QS]/1/3 saved=1/3 identity=True/True
        3 run: host=[QS] itemParent=null contains=True count=1 run=[QS] runParent=null range=[QS]/1/3 saved=1/3 identity=True/True
        post-returned
        post-after: host=[QS] itemParent=null contains=True count=1 run=[QS] runParent=null range=[QS]/1/3 saved=1/3 identity=True/True
        """;

    /// <summary>The native RecoverySpanSet trace.</summary>
    private const string RecoverySpanSet = """
        before: host=[] itemParent=null contains=False count=0 run=[S] runParent=item range=unset
        1 host: host=[S] itemParent=null contains=True count=1 run=[S] runParent=item range=unset
        caught=InvalidOperationException/True
        after-failure: host=[S] itemParent=null contains=True count=1 run=[S] runParent=item range=[S]/2/3 saved=2/3 identity=True/True
        post-enter set
        2 run: host=[S] itemParent=null contains=True count=1 run=[] runParent=item range=[]/2/2 saved=2/2 identity=True/False
        3 host: host=[] itemParent=null contains=True count=1 run=[] runParent=item range=[]/2/2 saved=2/2 identity=True/False
        4 host: host=[Q] itemParent=null contains=True count=1 run=[] runParent=item range=[]/2/2 saved=2/3 identity=True/False
        5 run: host=[Q] itemParent=null contains=True count=1 run=[Q] runParent=item range=[]/2/2 saved=2/3 identity=True/False
        6 run: host=[Q] itemParent=null contains=True count=1 run=[Q] runParent=item range=[]/2/2 saved=2/3 identity=True/False
        post-returned
        post-after: host=[Q] itemParent=null contains=True count=1 run=[Q] runParent=item range=[]/2/2 saved=2/3 identity=True/False
        """;

    /// <summary>The native RecoverySpanEmpty trace.</summary>
    private const string RecoverySpanEmpty = """
        before: host=[] itemParent=null contains=False count=0 run=[S] runParent=item range=unset
        1 host: host=[S] itemParent=null contains=True count=1 run=[S] runParent=item range=unset
        caught=InvalidOperationException/True
        after-failure: host=[S] itemParent=null contains=True count=1 run=[S] runParent=item range=[S]/2/3 saved=2/3 identity=True/True
        post-enter empty
        2 run: host=[S] itemParent=null contains=True count=1 run=[] runParent=item range=[]/2/2 saved=2/2 identity=True/False
        3 host: host=[] itemParent=null contains=True count=1 run=[] runParent=item range=[]/2/2 saved=2/2 identity=True/False
        4 run: host=[] itemParent=null contains=True count=1 run=[] runParent=item range=[]/2/2 saved=2/2 identity=True/False
        post-returned
        post-after: host=[] itemParent=null contains=True count=1 run=[] runParent=item range=[]/2/2 saved=2/2 identity=True/False
        """;

    /// <summary>The native RecoverySpanInsert trace.</summary>
    private const string RecoverySpanInsert = """
        before: host=[] itemParent=null contains=False count=0 run=[S] runParent=item range=unset
        1 host: host=[S] itemParent=null contains=True count=1 run=[S] runParent=item range=unset
        caught=InvalidOperationException/True
        after-failure: host=[S] itemParent=null contains=True count=1 run=[S] runParent=item range=[S]/2/3 saved=2/3 identity=True/True
        post-enter insert
        2 host: host=[QS] itemParent=null contains=True count=1 run=[S] runParent=item range=[QS]/2/4 saved=2/4 identity=True/True
        3 run: host=[QS] itemParent=null contains=True count=1 run=[QS] runParent=item range=[QS]/2/4 saved=2/4 identity=True/True
        post-returned
        post-after: host=[QS] itemParent=null contains=True count=1 run=[QS] runParent=item range=[QS]/2/4 saved=2/4 identity=True/True
        """;

    /// <summary>The native RecoverySpanAdd trace.</summary>
    private const string RecoverySpanAdd = """
        before: host=[] itemParent=null contains=False count=0 run=[S] runParent=item range=unset
        1 host: host=[S] itemParent=null contains=True count=1 run=[S] runParent=item range=unset
        caught=InvalidOperationException/True
        after-failure: host=[S] itemParent=null contains=True count=1 run=[S] runParent=item range=[S]/2/3 saved=2/3 identity=True/True
        post-enter spanadd
        2 host: host=[ST] itemParent=null contains=True count=1 run=[S] runParent=item range=[S]/2/3 saved=2/3 identity=True/True
        post-returned
        post-after: host=[ST] itemParent=null contains=True count=1 run=[S] runParent=item range=[S]/2/3 saved=2/3 identity=True/True
        """;
}
