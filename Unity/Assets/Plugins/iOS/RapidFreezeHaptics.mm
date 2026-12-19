#import <UIKit/UIKit.h>

extern "C" void RapidFreezeImpact(int collision)
{
    if (@available(iOS 10.0, *)) {
        UIImpactFeedbackStyle style = collision ? UIImpactFeedbackStyleMedium : UIImpactFeedbackStyleLight;
        UIImpactFeedbackGenerator *feedback = [[UIImpactFeedbackGenerator alloc] initWithStyle:style];
        [feedback impactOccurred];
#if !__has_feature(objc_arc)
        [feedback release];
#endif
    }
}
