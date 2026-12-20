// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Platform.Windows.Spelling;

namespace RPF.Platform.Windows.Tests;

/// <summary>
/// Checks the retries of WPF's <c>RetryHelper</c> around the calls of the Windows spell checking service, with a fake service that fails on request: three attempts, the object
/// that failed created again in between, and only the failures WPF raises as <see cref="System.Runtime.InteropServices.COMException"/> or
/// <see cref="UnauthorizedAccessException"/> retried.
/// </summary>
public sealed class WindowsSpellingRetryTests
{
    /// <summary>The language of the checks.</summary>
    private const string English = "en-US";

    /// <summary>The word that the fake service finds wrong.</summary>
    private const string Misspelled = "wrold";

    /// <summary>A suggested word.</summary>
    private const string World = "world";

    /// <summary>A word that is ignored.</summary>
    private const string Ignored = "rpf";

    /// <summary>An unspecified failure (<c>E_FAIL</c>), raised as a <see cref="System.Runtime.InteropServices.COMException"/>.</summary>
    private const int Failure = unchecked((int)0x80004005);

    /// <summary>A refused access (<c>E_ACCESSDENIED</c>), raised as an <see cref="UnauthorizedAccessException"/>.</summary>
    private const int AccessDenied = unchecked((int)0x80070005);

    /// <summary>A disconnected server (<c>RPC_E_DISCONNECTED</c>), raised as a <see cref="System.Runtime.InteropServices.COMException"/>.</summary>
    private const int Disconnected = unchecked((int)0x80010108);

    /// <summary>A wrong argument (<c>E_INVALIDARG</c>), raised as an <see cref="ArgumentException"/>.</summary>
    private const int InvalidArgument = unchecked((int)0x80070057);

    /// <summary>A null pointer (<c>E_POINTER</c>), raised as a <see cref="NullReferenceException"/>.</summary>
    private const int NullPointer = unchecked((int)0x80004003);

    /// <summary>A lack of memory (<c>E_OUTOFMEMORY</c>), raised as an <see cref="OutOfMemoryException"/>.</summary>
    private const int OutOfMemory = unchecked((int)0x8007000E);

    /// <summary>A success that answers no (<c>S_FALSE</c>).</summary>
    private const int FalseSuccess = 1;

    /// <summary>One failure more than a call has attempts.</summary>
    private const int MoreFailuresThanAttempts = WindowsSpellingRetry.Attempts + 1;

    /// <summary>The number of calls of an attempt and one retry.</summary>
    private const int TwoCalls = 2;

    /// <summary>The number of calls of every attempt.</summary>
    private const int ThreeCalls = WindowsSpellingRetry.Attempts;

    /// <summary>The number of calls of every attempt of one call and an attempt and a retry of the next.</summary>
    private const int FiveCalls = 5;

    /// <summary>The failures that are retried are those raised as a <c>COMException</c> or an <c>UnauthorizedAccessException</c>; successes are never failures.</summary>
    /// <param name="hresult">The result of the call.</param>
    /// <param name="transient">Whether it is retried.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(Failure, true)]
    [Arguments(AccessDenied, true)]
    [Arguments(Disconnected, true)]
    [Arguments(InvalidArgument, false)]
    [Arguments(WindowsSpellingRetry.NoInterface, false)]
    [Arguments(NullPointer, false)]
    [Arguments(OutOfMemory, false)]
    [Arguments(FalseSuccess, false)]
    [Arguments(0, false)]
    public async Task OnlyComAndAccessFailuresAreTransient(int hresult, bool transient) =>
        await Assert.That(WindowsSpellingRetry.IsTransient(hresult)).IsEqualTo(transient);

    /// <summary>A check that fails once is tried again with a new speller, the failed speller is disposed, and the new one reports the error.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AFailedCheckRecreatesTheSpeller()
    {
        using var scope = MisspellingScope();
        scope.Factory.CheckFailures.Enqueue(Failure);

        var correct = scope.Backend.IsCorrect(English, Misspelled);

        using (Assert.Multiple())
        {
            await Assert.That(correct).IsFalse();
            await Assert.That(scope.Factory.Checks).IsEqualTo(TwoCalls);
            await Assert.That(scope.Factory.Created.Count).IsEqualTo(TwoCalls);
            await Assert.That(scope.Factory.AllCheckers[0].IsDisposed).IsTrue();
            await Assert.That(scope.Factory.AllCheckers[1].IsDisposed).IsFalse();
            await Assert.That(scope.Factory.Reinitializations).IsEqualTo(0);
        }
    }

    /// <summary>A refused access is retried like a COM failure.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ARefusedAccessIsRetried()
    {
        using var scope = MisspellingScope();
        scope.Factory.CheckFailures.Enqueue(AccessDenied);
        scope.Factory.CheckFailures.Enqueue(Disconnected);

        await Assert.That(scope.Backend.IsCorrect(English, Misspelled)).IsFalse();
        await Assert.That(scope.Factory.Checks).IsEqualTo(ThreeCalls);
    }

    /// <summary>A speller created again ignores the words the backend ignores.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ARecreatedSpellerIgnoresTheIgnoredWords()
    {
        using var scope = MisspellingScope();
        scope.Backend.IgnoreWord(Ignored);
        scope.Factory.CheckFailures.Enqueue(Failure);

        _ = scope.Backend.IsCorrect(English, Misspelled);

        await Assert.That(scope.Factory.AllCheckers.Count).IsEqualTo(TwoCalls);
        await Assert.That(scope.Factory.AllCheckers[1].Ignored).IsEquivalentTo([Ignored]);
    }

    /// <summary>A check is tried three times; when every attempt fails the word has no error and no suggestion, and the next check starts again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ACheckGivesUpAfterThreeAttempts()
    {
        using var scope = MisspellingScope();
        for (var index = 0; index < MoreFailuresThanAttempts; index++)
        {
            scope.Factory.CheckFailures.Enqueue(Failure);
        }

        var correct = scope.Backend.IsCorrect(English, Misspelled);

        using (Assert.Multiple())
        {
            await Assert.That(correct).IsTrue();
            await Assert.That(scope.Factory.Checks).IsEqualTo(ThreeCalls);
            await Assert.That(scope.Factory.Created.Count).IsEqualTo(ThreeCalls);
            await Assert.That(scope.Factory.CheckFailures.Count).IsEqualTo(1);
        }

        await Assert.That(scope.Backend.Suggest(English, Misspelled)).IsEquivalentTo([World]);
        await Assert.That(scope.Factory.Checks).IsEqualTo(FiveCalls);
    }

    /// <summary>A failure that is not transient is not retried, and the check reports nothing.</summary>
    /// <param name="hresult">The failure.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(InvalidArgument)]
    [Arguments(WindowsSpellingRetry.NoInterface)]
    [Arguments(OutOfMemory)]
    public async Task OtherFailuresAreNotRetried(int hresult)
    {
        using var scope = MisspellingScope();
        scope.Factory.CheckFailures.Enqueue(hresult);
        scope.Factory.CheckFailures.Enqueue(hresult);

        var suggestions = scope.Backend.Suggest(English, Misspelled);

        await Assert.That(suggestions).IsEmpty();
        await Assert.That(scope.Factory.Checks).IsEqualTo(1);
        await Assert.That(scope.Factory.Created.Count).IsEqualTo(1);
    }

    /// <summary>As in WPF, a failure while the suggestions of an error are read retries the whole check.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AFailedSuggestionRetriesTheCheck()
    {
        using var scope = MisspellingScope();
        scope.Factory.SuggestFailures.Enqueue(Failure);

        var suggestions = scope.Backend.Suggest(English, Misspelled);

        await Assert.That(suggestions).IsEquivalentTo([World]);
        await Assert.That(scope.Factory.Checks).IsEqualTo(TwoCalls);
        await Assert.That(scope.Factory.Created.Count).IsEqualTo(TwoCalls);
    }

    /// <summary>
    /// A speller is created again with the retries of the service, which creates the service object again between them; when that fails too, the speller is gone and the
    /// language is no longer checked by the service.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ASpellerThatCannotBeRecreatedIsGone()
    {
        using var scope = MisspellingScope();
        scope.Factory.CheckFailures.Enqueue(Failure);
        for (var index = 0; index < WindowsSpellingRetry.Attempts; index++)
        {
            scope.Factory.CreateFailures.Enqueue(Failure);
        }

        var correct = scope.Backend.IsCorrect(English, Misspelled);

        using (Assert.Multiple())
        {
            await Assert.That(correct).IsTrue();
            await Assert.That(scope.Factory.CreateCalls).IsEqualTo(1 + WindowsSpellingRetry.Attempts);
            await Assert.That(scope.Factory.Reinitializations).IsEqualTo(WindowsSpellingRetry.Attempts - 1);
            await Assert.That(scope.Factory.AllCheckers[0].IsDisposed).IsTrue();
            await Assert.That(scope.Backend.CanCheck(English)).IsFalse();
        }
    }

    /// <summary>A speller is created again on the second attempt of the service, after the service object was created again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ARecreationRecoversAfterTheServiceIsRecreated()
    {
        using var scope = MisspellingScope();
        scope.Factory.CheckFailures.Enqueue(Failure);
        scope.Factory.CreateFailures.Enqueue(Failure);

        await Assert.That(scope.Backend.IsCorrect(English, Misspelled)).IsFalse();
        await Assert.That(scope.Factory.Reinitializations).IsEqualTo(1);
        await Assert.That(scope.Backend.CanCheck(English)).IsTrue();
    }

    /// <summary>As in WPF, the first speller of a language is created without retries.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheFirstSpellerIsCreatedWithoutRetries()
    {
        using var scope = new WindowsSpellingScope(English);
        scope.Factory.CreateFailures.Enqueue(Failure);

        await Assert.That(scope.Backend.CanCheck(English)).IsFalse();
        await Assert.That(scope.Factory.CreateCalls).IsEqualTo(1);
        await Assert.That(scope.Factory.Reinitializations).IsEqualTo(0);
    }

    /// <summary>Asking whether a language is supported is retried after the service object is created again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SupportIsRetriedAfterTheServiceIsRecreated()
    {
        using var scope = new WindowsSpellingScope(English);
        scope.Factory.SupportFailures.Enqueue(Failure);
        scope.Factory.SupportFailures.Enqueue(AccessDenied);

        await Assert.That(scope.Backend.CanCheck(English)).IsTrue();
        await Assert.That(scope.Factory.SupportCalls).IsEqualTo(ThreeCalls);
        await Assert.That(scope.Factory.Reinitializations).IsEqualTo(TwoCalls);
    }

    /// <summary>When the service object cannot be created again, the retries stop.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RetriesStopWhenTheServiceCannotBeRecreated()
    {
        using var scope = new WindowsSpellingScope(English);
        scope.Factory.RefuseReinitialize = true;
        scope.Factory.SupportFailures.Enqueue(Failure);

        await Assert.That(scope.Backend.CanCheck(English)).IsFalse();
        await Assert.That(scope.Factory.SupportCalls).IsEqualTo(1);
        await Assert.That(scope.Factory.Reinitializations).IsEqualTo(1);
    }

    /// <summary>Registering a dictionary is retried twice; a third failure leaves it unregistered.</summary>
    /// <param name="failures">The number of failing attempts.</param>
    /// <param name="registered">Whether the dictionary ends up registered.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(2, true)]
    [Arguments(3, false)]
    public async Task RegistrationIsRetried(int failures, bool registered)
    {
        using var scope = new WindowsSpellingScope(English);
        for (var index = 0; index < failures; index++)
        {
            scope.Factory.RegisterFailures.Enqueue(Failure);
        }

        using var dictionary = scope.Backend.AddCustomDictionary(English, [World]);

        await Assert.That(scope.Factory.Registered.Count).IsEqualTo(registered ? 1 : 0);
        await Assert.That(scope.Factory.Reinitializations).IsEqualTo(Math.Min(failures, WindowsSpellingRetry.Attempts - 1));
    }

    /// <summary>Taking a dictionary out is retried.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnregistrationIsRetried()
    {
        using var scope = new WindowsSpellingScope(English);
        var dictionary = scope.Backend.AddCustomDictionary(English, [World]);
        scope.Factory.UnregisterFailures.Enqueue(Disconnected);

        dictionary.Dispose();

        await Assert.That(scope.Factory.Registered).IsEmpty();
        await Assert.That(scope.Factory.Unregistered.Count).IsEqualTo(1);
        await Assert.That(scope.Factory.Reinitializations).IsEqualTo(1);
    }

    /// <summary>Ignoring a word is retried with a new speller, which ends up ignoring it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IgnoringIsRetried()
    {
        using var scope = MisspellingScope();
        scope.Factory.IgnoreFailures.Enqueue(Failure);

        scope.Backend.IgnoreWord(Ignored);

        await Assert.That(scope.Factory.AllCheckers.Count).IsEqualTo(TwoCalls);
        await Assert.That(scope.Factory.AllCheckers[1].Ignored).Contains(Ignored);
    }

    /// <summary>Makes a scope whose English speller exists and reports <see cref="Misspelled"/> with the suggestion <see cref="World"/>.</summary>
    /// <returns>The scope.</returns>
    private static WindowsSpellingScope MisspellingScope()
    {
        WindowsSpellingScope scope = new(English);
        scope.Factory.Errors[Misspelled] = [new(0, Misspelled.Length, WindowsSpellingErrorAction.GetSuggestions, string.Empty)];
        scope.Factory.Suggestions[Misspelled] = [World];
        _ = scope.Backend.CanCheck(English);
        return scope;
    }
}
