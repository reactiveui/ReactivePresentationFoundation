using System;
using System.Windows.Media.Imaging;

// Compiled against the genuine reference assembly. Construction belongs solely
// to the standalone candidate fixture; this caller uses only the public getter.
public static class DownloadProgressReferenceCaller
{
    public static int Read(DownloadProgressEventArgs value) => value.Progress;

    public static void Verify(DownloadProgressEventArgs value, int expected)
    {
        if (Read(value) != expected || Read(value) != expected)
            throw new InvalidOperationException("Progress payload changed");
        if (value is not EventArgs)
            throw new InvalidOperationException("EventArgs base identity");
    }
}
