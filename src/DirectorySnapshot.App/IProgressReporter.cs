using System;

namespace DirectorySnapshot.App;

public interface IProgressReporter
{
    void ReportProgress(int percentage, string status, string detail);
    void ReportTimeEstimate(TimeSpan estimated);
    bool IsCancellationRequested { get; }
}

public class ProgressEventArgs : EventArgs
{
    public int Percentage { get; }
    public string Status { get; }
    public string Detail { get; }
    public TimeSpan? EstimatedTimeRemaining { get; }

    public ProgressEventArgs(int percentage, string status, string detail, TimeSpan? estimatedTimeRemaining = null)
    {
        Percentage = percentage;
        Status = status;
        Detail = detail;
        EstimatedTimeRemaining = estimatedTimeRemaining;
    }
}

public class DialogProgressReporter : IProgressReporter
{
    public event EventHandler<ProgressEventArgs>? ProgressChanged;

    private bool _cancellationRequested = false;

    public bool IsCancellationRequested => _cancellationRequested;

    public void RequestCancellation()
    {
        _cancellationRequested = true;
    }

    public void ReportProgress(int percentage, string status, string detail)
    {
        ProgressChanged?.Invoke(this, new ProgressEventArgs(percentage, status, detail));
    }

    public void ReportTimeEstimate(TimeSpan estimated)
    {
        ProgressChanged?.Invoke(this, new ProgressEventArgs(0, "", "", estimated));
    }
}