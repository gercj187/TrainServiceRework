namespace TrainServiceRework.Multiplayer
{
    /// <summary>
    /// Entry point of TrainServiceRework.Multiplayer.dll. TrainServiceRework.dll loads this DLL only when the
    /// multiplayer mod is active and calls Init() once (via reflection) – the bridge registers itself.
    /// </summary>
    public static class Entry
    {
        public static void Init()
        {
            ImmersiveServiceMultiplayer.Register(new MpBridge());
        }
    }
}
