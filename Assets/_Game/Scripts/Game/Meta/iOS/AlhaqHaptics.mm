// iPhone haptics for Sound.Buzz (update 1.7): the Taptic Engine's light, medium and heavy taps
// (UIImpactFeedbackGenerator), instead of Handheld.Vibrate's long buzz, which was all the iPhone had (and only for the
// longest buzzes). Prepared generators answer at once; a phone without a Taptic Engine simply does nothing.
#import <UIKit/UIKit.h>

static UIImpactFeedbackGenerator* gTap[3];

extern "C" void AlhaqHaptics_Tap(int strength)
{
    int i = strength < 0 ? 0 : strength > 2 ? 2 : strength;
    if (gTap[i] == nil)
    {
        UIImpactFeedbackStyle style = i == 0 ? UIImpactFeedbackStyleLight : i == 1 ? UIImpactFeedbackStyleMedium : UIImpactFeedbackStyleHeavy;
        gTap[i] = [[UIImpactFeedbackGenerator alloc] initWithStyle:style];
    }
    [gTap[i] impactOccurred];
    [gTap[i] prepare];
}
