/* Copyright 2022 Christian Fortini

   Licensed under the Apache License, Version 2.0 (the "License");
   you may not use this file except in compliance with the License.
   You may obtain a copy of the License at

       http://www.apache.org/licenses/LICENSE-2.0

   Unless required by applicable law or agreed to in writing, software
   distributed under the License is distributed on an "AS IS" BASIS,
   WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
   See the License for the specific language governing permissions and
   limitations under the License.
*/

using Common;

namespace ViewModel.Base;

/// <summary>
/// Runs an async action on the UI thread after a delay, e.g., to batch or skip work during rapid changes.
/// - Schedule: run the action after a delay, unless a run is already scheduled (later calls don't postpone it)
/// - Reschedule: (re)start the delay, replacing any scheduled run (later calls postpone it)
/// - Cancel: cancel the scheduled run, if any
/// Use from the UI thread only: the action runs on the thread that scheduled it.
/// </summary>
public sealed class DelayedAction
{
    public DelayedAction(Func<Task> action)
    {
        this.action = action;
    }

    /// <summary>
    /// Whether a run is scheduled and has not started yet
    /// </summary>
    public bool IsScheduled => cancellationTokenSource != null;

    /// <summary>
    /// Run the action after the given delay, unless a run is already scheduled
    /// </summary>
    public void Schedule(TimeSpan delay)
    {
        if (!IsScheduled)
        {
            Start(delay);
        }
    }

    /// <summary>
    /// Run the action after the given delay, replacing any scheduled run
    /// </summary>
    public void Reschedule(TimeSpan delay)
    {
        Cancel();
        Start(delay);
    }

    /// <summary>
    /// Cancel the scheduled run, if any. Does not affect a run that has already started.
    /// </summary>
    public void Cancel()
    {
        cancellationTokenSource?.Cancel();
        cancellationTokenSource = null;
    }

    private async void Start(TimeSpan delay)
    {
        var cts = new CancellationTokenSource();
        cancellationTokenSource = cts;

        try
        {
            // Awaiting on the UI thread resumes on the UI thread
            await Task.Delay(delay, cts.Token);
        }
        catch (TaskCanceledException)
        {
            return;
        }

        if (cts.IsCancellationRequested)
        {
            return;
        }

        cancellationTokenSource = null;

        try
        {
            await action();
        }
        catch (Exception e)
        {
            // Don't let an exception escape this async void method and crash the app
            Logger.Log.Error($"Delayed action failed: {e.Message}");
        }
    }

    private readonly Func<Task> action;
    private CancellationTokenSource? cancellationTokenSource;
}
