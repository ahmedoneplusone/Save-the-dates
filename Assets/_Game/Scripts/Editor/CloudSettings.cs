namespace Alhaq.EditorTools
{
    /// <summary>
    /// Switches for the cloud save (Game/Meta/CloudSync.cs; the merge is Core/CloudSave.cs).
    ///
    /// ICloud: give the Xcode project the iCloud key-value storage capability (IosPostBuild). Turn it on only once the
    /// game is signed by an Apple Developer Program team (paid): a free Apple ID cannot sign the iCloud entitlement, so a
    /// build with it would not install through Sideloadly. Off, the iCloud code is in the game but keeps nothing.
    ///
    /// Android: the save goes to Play Games saved games once the Google Play Games plugin for Unity is imported, its
    /// Android Setup run with the game's Play Console resources, Saved Games switched on in the Play Console, and
    /// ALHAQ_PGS added to the Android scripting defines (that builds PlayGames/PlayGamesStore.cs). Nothing to switch here.
    /// </summary>
    public static class CloudSettings
    {
        public const bool ICloud = false;
    }
}
