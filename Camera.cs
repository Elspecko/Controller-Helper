static class Camera
{
    // Use the same held-key set as movement to avoid double releases.
    public static void AddKeys(Profile profile, Pad pad, List<Keys> keys)
    {
        if (keys.Any(k => k is Keys.ControlKey or Keys.Menu or Keys.ShiftKey)) return;
        int x = profile.FlipX ? -pad.RX : pad.RX;
        int y = profile.FlipY ? -pad.RY : pad.RY;
        int zone = profile.CameraZone;
        if (x < -zone) keys.AddRange(Chords.Parse(profile.CameraKeys[0]));
        if (x > zone) keys.AddRange(Chords.Parse(profile.CameraKeys[1]));
        if (y < -zone) keys.AddRange(Chords.Parse(profile.CameraKeys[2]));
        if (y > zone) keys.AddRange(Chords.Parse(profile.CameraKeys[3]));
    }
}
