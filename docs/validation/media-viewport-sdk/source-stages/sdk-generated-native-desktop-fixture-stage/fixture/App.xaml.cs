// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace SdkNativeDesktopFixture;

/// <summary>Enters genuine derived construction through the actual compiler-generated application entry point.</summary>
public partial class App : System.Windows.Application
{
    /// <summary>Builds actual native owners and either enters Run or fails during the admitted constructor attempt.</summary>
    public App()
    {
        var observation = new NativeObservation(this);
        AppDomain.CurrentDomain.SetData("RPF.SDK.NativeFixture.Finalize", new Func<Exception?, bool>(observation.Complete));
        observation.Show();
        if (observation.Mode == "constructor-throw")
        {
            observation.WaitInsideConstructor();
            throw observation.ExpectedFailure;
        }

        observation.StartTimer();
    }
}
