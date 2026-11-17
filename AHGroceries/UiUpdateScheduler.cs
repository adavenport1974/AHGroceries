using Microsoft.Maui.ApplicationModel;

namespace AHGroceries;

internal static class UiUpdateScheduler
{
    public static Task RunAfterRecyclerViewIdleAsync(Action update)
    {
        ArgumentNullException.ThrowIfNull(update);

#if ANDROID
        var completion = new TaskCompletionSource<object?>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var handler = new Android.OS.Handler(Android.OS.Looper.MainLooper);

        void TryUpdate()
        {
            try
            {
                var activity = Platform.CurrentActivity;
                var root = activity?.Window?.DecorView;

                if (root != null && HasBusyRecyclerView(root))
                {
                    handler.PostDelayed(TryUpdate, 16);
                    return;
                }

                // RecyclerView can still enter its layout pass immediately
                // after IsComputingLayout becomes false. Move the mutation
                // to the next frame so the current traversal has completely
                // returned before publishing collection notifications.
                handler.Post(() =>
                {
                    try
                    {
                        update();
                        completion.TrySetResult(null);
                    }
                    catch (Exception ex)
                    {
                        completion.TrySetException(ex);
                    }
                });
            }
            catch (Exception ex)
            {
                completion.TrySetException(ex);
            }
        }

        handler.Post(TryUpdate);
        return completion.Task;
#else
        return MainThread.InvokeOnMainThreadAsync(update);
#endif
    }

#if ANDROID
    private static bool HasBusyRecyclerView(Android.Views.View view)
    {
        if (view is AndroidX.RecyclerView.Widget.RecyclerView recyclerView &&
            (recyclerView.IsComputingLayout ||
             recyclerView.ScrollState !=
             AndroidX.RecyclerView.Widget.RecyclerView.ScrollStateIdle))
        {
            return true;
        }

        if (view is not Android.Views.ViewGroup group)
        {
            return false;
        }

        for (var index = 0; index < group.ChildCount; index++)
        {
            var child = group.GetChildAt(index);
            if (child != null && HasBusyRecyclerView(child))
            {
                return true;
            }
        }

        return false;
    }
#endif
}
