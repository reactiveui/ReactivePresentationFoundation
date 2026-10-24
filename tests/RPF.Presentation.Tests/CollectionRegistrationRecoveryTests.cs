// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace RPF.Presentation.Tests;

/// <summary>Checks configured-view recovery after registration callbacks fail.</summary>
[NotInParallel]
public sealed class CollectionRegistrationRecoveryTests
{
    /// <summary>Ending initialization retries discovery without repeating completed registration notifications.</summary>
    /// <param name="collectionFailure">Whether the collection notification fails before view creation.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task EndInitializationRecoversAfterRegistrationFailure(bool collectionFailure)
    {
        var items = new ArrayList { "item" };
        var configured = new CollectionViewSource();
        var expected = new InvalidOperationException("registration failure");
        var collections = 0;
        var views = 0;
        void OnCollection(object? sender, CollectionRegisteringEventArgs args)
        {
            _ = sender;
            if (!ReferenceEquals(args.Collection, items))
            {
                return;
            }

            collections++;
            if (!collectionFailure)
            {
                return;
            }

            throw expected;
        }

        void OnView(object? sender, CollectionViewRegisteringEventArgs args)
        {
            _ = sender;
            if (!ReferenceEquals(args.CollectionView.SourceCollection, items))
            {
                return;
            }

            views++;
            if (collectionFailure)
            {
                return;
            }

            throw expected;
        }

        BindingOperations.CollectionRegistering += OnCollection;
        BindingOperations.CollectionViewRegistering += OnView;
        try
        {
            await Assert.That(() => configured.Source = items).Throws<InvalidOperationException>();
        }
        finally
        {
            BindingOperations.CollectionRegistering -= OnCollection;
            BindingOperations.CollectionViewRegistering -= OnView;
        }

        await Assert.That(configured.View).IsNull();
        ((ISupportInitialize)configured).EndInit();
        var recovered = configured.View;
        await Assert.That(configured.Source).IsSameReferenceAs(items);
        await Assert.That((object)recovered.SourceCollection).IsSameReferenceAs(items);
        await Assert.That(recovered).IsSameReferenceAs(configured.View);
        await Assert.That(collections).IsEqualTo(1);
        await Assert.That(views).IsEqualTo(collectionFailure ? 0 : 1);
    }
}
