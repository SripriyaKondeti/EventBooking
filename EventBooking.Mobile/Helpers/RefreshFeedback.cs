namespace EventBooking.Mobile.Helpers;

/// <summary>Gives the ↻ button a visible response: the page dips and settles back.</summary>
public static class RefreshFeedback
{
    public static async Task PlayAsync(VisualElement body)
    {
        body.AbortAnimation("RefreshDip");

        var done = new TaskCompletionSource();
        var dip = new Animation
        {
            { 0, 0.35, new Animation(v => { body.Opacity = v; }, 1, 0.35, Easing.CubicIn) },
            { 0, 0.35, new Animation(v => { body.TranslationY = v; }, 0, 14, Easing.CubicIn) },
            { 0.35, 1, new Animation(v => { body.Opacity = v; }, 0.35, 1, Easing.CubicOut) },
            { 0.35, 1, new Animation(v => { body.TranslationY = v; }, 14, 0, Easing.SpringOut) },
        };
        dip.Commit(body, "RefreshDip", length: 520, finished: (_, _) =>
        {
            body.Opacity = 1;
            body.TranslationY = 0;
            done.TrySetResult();
        });
        await done.Task;
    }
}
