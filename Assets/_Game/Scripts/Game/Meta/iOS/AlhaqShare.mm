// The OS share sheet for the brag image (update 1.7): hands a PNG (and a line of text) to UIActivityViewController,
// so the player can send it to Snapchat, WhatsApp, Messages or anywhere else. The game never uploads anything itself.
#import <UIKit/UIKit.h>

extern "C" void AlhaqShare_Image(const char* path, const char* text)
{
    NSString* p = path ? [NSString stringWithUTF8String:path] : nil;
    NSString* t = text ? [NSString stringWithUTF8String:text] : @"";
    UIImage* img = (p != nil) ? [UIImage imageWithContentsOfFile:p] : nil;

    NSMutableArray* items = [NSMutableArray array];
    if (img != nil) [items addObject:img];
    if (t.length > 0) [items addObject:t];
    if (items.count == 0) return;

    dispatch_async(dispatch_get_main_queue(), ^{
        UIActivityViewController* vc = [[UIActivityViewController alloc] initWithActivityItems:items applicationActivities:nil];
        UIViewController* root = UnityGetGLViewController();
        // iPad wants a source for the popover, or it crashes
        if (vc.popoverPresentationController != nil)
        {
            vc.popoverPresentationController.sourceView = root.view;
            vc.popoverPresentationController.sourceRect = CGRectMake(root.view.bounds.size.width / 2, root.view.bounds.size.height / 2, 1, 1);
            vc.popoverPresentationController.permittedArrowDirections = 0;
        }
        [root presentViewController:vc animated:YES completion:nil];
    });
}
