// iCloud key-value storage for the save (CloudSync.cs, ICloudKeyValueStore). Needs the iCloud key-value entitlement
// (CloudSettings.ICloud in the Editor scripts); without it NSUbiquitousKeyValueStore keeps nothing and these calls are harmless.
#import <Foundation/Foundation.h>
#include <string.h>
#include <stdlib.h>

extern "C" void UnitySendMessage(const char* obj, const char* method, const char* msg);

static NSString* gListener = nil;
static id gObserver = nil;

static char* AlhaqCopy(NSString* s)
{
    if (s == nil) return NULL;
    const char* u = [s UTF8String];
    char* r = (char*)malloc(strlen(u) + 1);                // freed by the C# marshaller
    strcpy(r, u);
    return r;
}

extern "C" bool AlhaqCloud_Start(const char* listener)
{
    gListener = [NSString stringWithUTF8String:listener];
    NSUbiquitousKeyValueStore* store = [NSUbiquitousKeyValueStore defaultStore];
    if (gObserver == nil)
    {
        // another device changed the copy (or this phone first got it from iCloud): tell the game
        gObserver = [[NSNotificationCenter defaultCenter] addObserverForName:NSUbiquitousKeyValueStoreDidChangeExternallyNotification
            object:store queue:[NSOperationQueue mainQueue] usingBlock:^(NSNotification* note) {
                if (gListener != nil) UnitySendMessage([gListener UTF8String], "OnCloudChanged", "");
            }];
    }
    return [store synchronize];                             // NO when the app has no iCloud key-value entitlement
}

extern "C" char* AlhaqCloud_Load(const char* key)
{
    return AlhaqCopy([[NSUbiquitousKeyValueStore defaultStore] stringForKey:[NSString stringWithUTF8String:key]]);
}

extern "C" void AlhaqCloud_Save(const char* key, const char* value)
{
    NSUbiquitousKeyValueStore* store = [NSUbiquitousKeyValueStore defaultStore];
    [store setString:[NSString stringWithUTF8String:value] forKey:[NSString stringWithUTF8String:key]];
    [store synchronize];
}
