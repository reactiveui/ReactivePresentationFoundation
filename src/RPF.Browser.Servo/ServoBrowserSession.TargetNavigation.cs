// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo;

/// <content>Submits owned payloads to native browsing contexts.</content>
public sealed partial class ServoBrowserSession
{
    /// <summary>Submits a correlated target request without changing the root document URI.</summary>
    /// <param name="request">The destination, target and optional payload.</param>
    /// <param name="requestId">The nonzero host request identifier.</param>
    internal unsafe void LoadTarget(RPF.Presentation.BrowserNavigationRequest request, ulong requestId)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentOutOfRangeException.ThrowIfZero(requestId);
        if (!request.Uri.IsAbsoluteUri || request.Uri.OriginalString.Contains('\0'))
        {
            throw new ArgumentException("An absolute URI without NUL characters is required.", nameof(request));
        }

        if (string.IsNullOrEmpty(request.TargetFrameName) || request.TargetFrameName.Contains('\0'))
        {
            throw new ArgumentException("A target name without NUL characters is required.", nameof(request));
        }

        VerifyAvailable();
        var encoding = new UTF8Encoding(false, true);
        var uri = encoding.GetBytes(request.Uri.AbsoluteUri);
        var target = encoding.GetBytes(request.TargetFrameName);
        var headers = encoding.GetBytes(request.AdditionalHeaders ?? string.Empty);
        var body = request.PostData.GetValueOrDefault();
        fixed (byte* uriPointer = uri)
        {
            fixed (byte* targetPointer = target)
            {
                fixed (byte* headersPointer = headers)
                {
                    fixed (byte* bodyPointer = body.Span)
                    {
                        ThrowIfFailed(NativeMethods.LoadTargetNavigation(_handle, new TargetNavigationInput
                        {
                            Url = uriPointer,
                            UrlLength = (nuint)uri.Length,
                            Target = targetPointer,
                            TargetLength = (nuint)target.Length,
                            Headers = headersPointer,
                            HeadersLength = (nuint)headers.Length,
                            Body = bodyPointer,
                            BodyLength = (nuint)body.Length,
                            BodyPresent = request.PostData is null ? 0U : 1U,
                            RequestId = requestId,
                        }));
                    }
                }
            }
        }
    }
}
