#import <UIKit/UIKit.h>
#import <UserNotifications/UserNotifications.h>
#import "AppDelegateListener.h"
#include <stdlib.h>
#include <string.h>

@interface MemotopiaPush : NSObject <AppDelegateListener, UNUserNotificationCenterDelegate>
@property(nonatomic, copy) NSString *token;
@property(nonatomic, copy) NSString *permission;
@property(nonatomic, weak) id<UNUserNotificationCenterDelegate> previous;
@property(nonatomic) BOOL openChallenges;
@property(nonatomic) BOOL enabled;
+ (instancetype)shared;
- (void)refresh;
@end

@implementation MemotopiaPush
+ (instancetype)shared {
    static MemotopiaPush *instance;
    static dispatch_once_t once;
    dispatch_once(&once, ^{
        instance = [MemotopiaPush new];
        instance.token = @""; instance.permission = @"unknown";
        UnityRegisterAppDelegateListener(instance);
    });
    return instance;
}
+ (void)load {
    dispatch_async(dispatch_get_main_queue(), ^{
        MemotopiaPush *instance = [self shared];
        UNUserNotificationCenter *center = UNUserNotificationCenter.currentNotificationCenter;
        if (center.delegate != instance) { instance.previous = center.delegate; center.delegate = instance; }
        [instance refresh];
    });
}
- (void)refresh {
    [UNUserNotificationCenter.currentNotificationCenter getNotificationSettingsWithCompletionHandler:^(UNNotificationSettings *settings) {
        dispatch_async(dispatch_get_main_queue(), ^{
            self.permission = settings.authorizationStatus == UNAuthorizationStatusNotDetermined ? @"unknown" :
                settings.authorizationStatus == UNAuthorizationStatusDenied ? @"denied" : @"allowed";
            if (self.enabled && [self.permission isEqualToString:@"allowed"])
                [UIApplication.sharedApplication registerForRemoteNotifications];
        });
    }];
}
- (void)didRegisterForRemoteNotificationsWithDeviceToken:(NSNotification *)notification {
    // Unity2019 places the provider's NSData directly in userInfo, despite the declared NSDictionary type.
    id payload = notification.userInfo;
    NSData *data = [payload isKindOfClass:NSData.class] ? payload :
        [payload isKindOfClass:NSDictionary.class] ? payload[@"deviceToken"] : nil;
    if (![data isKindOfClass:NSData.class]) return;
    const unsigned char *bytes = (const unsigned char *)data.bytes;
    NSMutableString *value = [NSMutableString stringWithCapacity:data.length * 2];
    for (NSUInteger i = 0; i < data.length; ++i) [value appendFormat:@"%02x", bytes[i]];
    self.token = value;
}
- (void)didFailToRegisterForRemoteNotificationsWithError:(NSNotification *)notification {
    self.token = @""; // An unavailable network is retried on foreground; never expose the error or token.
}
- (void)userNotificationCenter:(UNUserNotificationCenter *)center willPresentNotification:(UNNotification *)notification
        withCompletionHandler:(void (^)(UNNotificationPresentationOptions))completionHandler {
    // The app already shows challenge invitations in the foreground.
    completionHandler(UNNotificationPresentationOptionNone);
}
- (void)userNotificationCenter:(UNUserNotificationCenter *)center didReceiveNotificationResponse:(UNNotificationResponse *)response
        withCompletionHandler:(void (^)(void))completionHandler {
    if ([response.notification.request.content.userInfo[@"route"] isEqual:@"challenges"])
        self.openChallenges = YES;
    if ([self.previous respondsToSelector:@selector(userNotificationCenter:didReceiveNotificationResponse:withCompletionHandler:)])
        [self.previous userNotificationCenter:center didReceiveNotificationResponse:response withCompletionHandler:completionHandler];
    else completionHandler();
}
@end

static NSString *MemotopiaReadAPNsEnvironment(void) {
    // Development/ad-hoc profiles declare the environment. Store installs have no embedded profile.
    NSString *path = [NSBundle.mainBundle pathForResource:@"embedded" ofType:@"mobileprovision"];
    NSData *profile = path ? [NSData dataWithContentsOfFile:path] : nil;
    if (profile) {
        NSData *startMarker = [@"<?xml" dataUsingEncoding:NSUTF8StringEncoding];
        NSData *endMarker = [@"</plist>" dataUsingEncoding:NSUTF8StringEncoding];
        NSRange start = [profile rangeOfData:startMarker options:0 range:NSMakeRange(0, profile.length)];
        NSRange end = [profile rangeOfData:endMarker options:0 range:NSMakeRange(0, profile.length)];
        if (start.location != NSNotFound && end.location != NSNotFound && end.location > start.location) {
            NSData *xml = [profile subdataWithRange:NSMakeRange(start.location, end.location + end.length - start.location)];
            id plist = [NSPropertyListSerialization propertyListWithData:xml options:NSPropertyListImmutable format:nil error:nil];
            if ([plist isKindOfClass:NSDictionary.class] && [plist[@"Entitlements"][@"aps-environment"] isEqual:@"development"])
                return @"sandbox";
        }
    }
    return @"production";
}
static NSString *MemotopiaAPNsEnvironment(void) {
    static NSString *environment; static dispatch_once_t once;
    dispatch_once(&once, ^{ environment = MemotopiaReadAPNsEnvironment(); });
    return environment;
}
extern "C" {
    void MemotopiaPushSetEnabled(bool enabled) {
        dispatch_async(dispatch_get_main_queue(), ^{
            MemotopiaPush *instance = [MemotopiaPush shared]; instance.enabled = enabled;
            if (enabled) [instance refresh];
            else {
                instance.openChallenges = NO;
                [UNUserNotificationCenter.currentNotificationCenter removeAllDeliveredNotifications];
            }
        });
    }
    void MemotopiaPushRequestPermission(void) {
        [UNUserNotificationCenter.currentNotificationCenter requestAuthorizationWithOptions:(UNAuthorizationOptionAlert | UNAuthorizationOptionBadge | UNAuthorizationOptionSound)
            completionHandler:^(BOOL granted, NSError *error) { [[MemotopiaPush shared] refresh]; }];
    }
    void MemotopiaPushOpenSettings(void) {
        dispatch_async(dispatch_get_main_queue(), ^{
            [UIApplication.sharedApplication openURL:[NSURL URLWithString:UIApplicationOpenSettingsURLString] options:@{} completionHandler:nil];
        });
    }
    void MemotopiaPushRefresh(void) { [[MemotopiaPush shared] refresh]; }
    char *MemotopiaPushState(void) {
        MemotopiaPush *instance = [MemotopiaPush shared];
        NSDictionary *state = @{@"permission":instance.permission ?: @"unknown", @"token":instance.token ?: @"", @"environment":MemotopiaAPNsEnvironment(), @"open":@(instance.openChallenges)};
        instance.openChallenges = NO;
        NSData *data = [NSJSONSerialization dataWithJSONObject:state options:0 error:nil];
        return strdup([[NSString alloc] initWithData:data encoding:NSUTF8StringEncoding].UTF8String);
    }
    void MemotopiaPushFree(void *value) { free(value); }
}
