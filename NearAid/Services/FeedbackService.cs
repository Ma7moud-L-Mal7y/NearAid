namespace NearAid.Services;

/// <summary>
/// Provides subtle, role-appropriate sound and vibration feedback,
/// respecting the user's "sound_enabled" setting.
/// </summary>
public static class FeedbackService
{
    private static bool IsEnabled => Preferences.Default.Get("sound_enabled", true);

    /// <summary>
    /// Urgent alert feedback for medics: double-pulse vibration + default notification tone.
    /// </summary>
    public static void IncomingAlert()
    {
        if (!IsEnabled) return;
        PlayNotificationTone();
        VibratePattern([250, 120, 250]);
    }

    /// <summary>
    /// Crisp single-tap feedback for medic status actions (accept, decline, en-route, arrived, close).
    /// </summary>
    public static void MedicAction()
    {
        if (!IsEnabled) return;
        VibrateSingle(45);
    }

    /// <summary>
    /// Quiet reassuring vibration for bystanders when an emergency request is sent (no sound).
    /// </summary>
    public static void RequesterSent()
    {
        if (!IsEnabled) return;
        VibrateSingle(60);
    }

    /// <summary>
    /// Gentle double-pulse vibration for bystanders when a medic accepts or arrives (no sound).
    /// </summary>
    public static void RequesterStatusUpdate()
    {
        if (!IsEnabled) return;
        VibratePattern([70, 90, 70]);
    }

    private static void VibrateSingle(int milliseconds)
    {
        try
        {
            if (Vibration.Default.IsSupported)
                Vibration.Default.Vibrate(TimeSpan.FromMilliseconds(milliseconds));
        }
        catch { }
    }

    private static void VibratePattern(int[] durationsMs)
    {
        _ = Task.Run(async () =>
        {
            try
            {
                if (!Vibration.Default.IsSupported) return;
                for (var i = 0; i < durationsMs.Length; i++)
                {
                    if (i % 2 == 0)
                        Vibration.Default.Vibrate(TimeSpan.FromMilliseconds(durationsMs[i]));
                    else
                        await Task.Delay(durationsMs[i]);
                    if (i % 2 == 0 && i + 1 < durationsMs.Length)
                        await Task.Delay(durationsMs[i]);
                }
            }
            catch { }
        });
    }

    private static void PlayNotificationTone()
    {
#if ANDROID
        try
        {
            var context = global::Android.App.Application.Context;
            var uri = global::Android.Media.RingtoneManager.GetDefaultUri(global::Android.Media.RingtoneType.Notification);
            if (uri is null) return;
            var ringtone = global::Android.Media.RingtoneManager.GetRingtone(context, uri);
            ringtone?.Play();
        }
        catch { }
#endif
    }
}
