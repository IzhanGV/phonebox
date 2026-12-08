#if WINDOWS
using System.Windows.Forms;

namespace PhoneBox.Agent;

/// <summary>Windows' own folder window, over the other windows. One at a time.</summary>
internal static class FolderDialog
{
    private static int _open;

    /// <summary>The folder chosen, or null: cancelled, or a window is already open.</summary>
    public static Task<string?> PickAsync()
    {
        if (Interlocked.Exchange(ref _open, 1) != 0) return Task.FromResult<string?>(null);
        var done = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                using var owner = new Form { TopMost = true };
                using var dialog = new FolderBrowserDialog { UseDescriptionForTitle = true, Description = "PhoneBox", ShowNewFolderButton = false };
                done.SetResult(dialog.ShowDialog(owner) == DialogResult.OK ? dialog.SelectedPath : null);
            }
            catch (Exception ex) { done.SetException(ex); }
            finally { Interlocked.Exchange(ref _open, 0); }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA); // the shell's dialogs need a single-threaded apartment
        thread.Start();
        return done.Task;
    }
}
#endif
