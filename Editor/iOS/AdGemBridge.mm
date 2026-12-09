#import <objc/runtime.h>

#import "AdGemSdk/AdGemSdk-Swift.h"
#import "AdGemOfferwallDelegate.h"

#pragma clang diagnostic push
#pragma ide diagnostic ignored "OCUnusedGlobalDeclarationInspection"

typedef void(AdGemVoidCallbackDelegate)(void *actionPtr);
typedef void(AdGemErrorCallbackDelegate)(void *actionPtr, int code, const char *message);
typedef void(AdGemRewardCallbackDelegate)(void *actionPtr, int amount, long long campaignId, const char *user,
                                          const char *signature, const char *rewardRef, const char *source);

/// The SDK holds its delegate weakly, even though the generated header declares the class property
/// `strong`. If it is released the offer wall still shows and every callback stops, silently, so
/// this file owns it -- correctly under both ARC and manual retain/release. The same object is the
/// event listener, which the SDK holds strongly until close().
static AdGemOfferwallDelegate *_adGemDelegate = nil;

static void adGemRelease(id object) {
#if !__has_feature(objc_arc)
    [object release];
#endif
}

/// AdGemDelegate's methods are `@objc optional`, so failing to implement one is silence at runtime
/// rather than a compile error. AdGemEventListener's method is required, so the compiler checks it.
static void adGemVerifyDelegate(void) {
    SEL selectors[] = {
        @selector(offerwallLoadingFailedWithError:)
    };

    for (size_t i = 0; i < sizeof(selectors) / sizeof(selectors[0]); i++) {
        if (![_adGemDelegate respondsToSelector:selectors[i]]) {
            NSLog(@"[AdGem] BUG: AdGemOfferwallDelegate does not implement %@",
                  NSStringFromSelector(selectors[i]));
        }
        if (protocol_getMethodDescription(@protocol(AdGemDelegate), selectors[i], NO, YES).name == NULL) {
            NSLog(@"[AdGem] BUG: AdGemDelegate no longer declares %@ -- the SDK's API changed",
                  NSStringFromSelector(selectors[i]));
        }
    }
}

static void adGemClearDelegate(void) {
    if (_adGemDelegate == nil)
        return;

    if ([AdGem delegate] == _adGemDelegate)
        [AdGem setDelegate:nil];

    [AdGem removeEventListener:_adGemDelegate];

    AdGemOfferwallDelegate *old = _adGemDelegate;
    _adGemDelegate = nil;
    adGemRelease(old);
}

extern "C" {

NSString* createNSStringFrom(const char * cstring) {
    return [NSString stringWithUTF8String:(cstring ?: "")];
}

void _adgemSetDelegate(AdGemErrorCallbackDelegate onFailed, void* onFailedPtr,
                       AdGemVoidCallbackDelegate onOpened, void* onOpenedPtr,
                       AdGemVoidCallbackDelegate onClosed, void* onClosedPtr,
                       AdGemErrorCallbackDelegate onSessionFailed, void* onSessionFailedPtr,
                       AdGemRewardCallbackDelegate onReward, void* onRewardPtr) {
    adGemClearDelegate();

    _adGemDelegate = [[AdGemOfferwallDelegate alloc] init];

    // The reverse P/Invoke marshals each string before returning, so the autoreleased buffers outlive
    // the call and need no copy.

    _adGemDelegate.onOfferwallFailed = ^(NSInteger code, NSString *message) {
        onFailed(onFailedPtr, (int)code, [message UTF8String]);
    };

    _adGemDelegate.onOfferwallOpened = ^{
        onOpened(onOpenedPtr);
    };

    _adGemDelegate.onOfferwallClosed = ^{
        onClosed(onClosedPtr);
    };

    _adGemDelegate.onSessionFailed = ^(NSInteger code, NSString *message) {
        onSessionFailed(onSessionFailedPtr, (int)code, [message UTF8String]);
    };

    _adGemDelegate.onRewardReceived = ^(NSInteger amount, long long campaignId, NSString *user,
                                        NSString *signature, NSString *rewardRef, NSString *source) {
        onReward(onRewardPtr, (int)amount, campaignId, [user UTF8String], [signature UTF8String],
                 [rewardRef UTF8String], [source UTF8String]);
    };

    [AdGem setDelegate:_adGemDelegate];

    if ([AdGem delegate] == nil) {
        NSLog(@"[AdGem] BUG: AdGem.delegate was zeroed on assignment -- this bridge is not retaining "
              @"AdGemOfferwallDelegate, and no offer wall callbacks will arrive.");
    }

    adGemVerifyDelegate();
}

void _adgemInitialize(const char* appId, const char* frameworkName, const char* frameworkVersion,
                      const char* frameworkSdkVersion) {
    // close() drops every listener, so it goes back on with each initialize. Before it, so that a
    // session failing straight away is still heard; registering twice registers once.
    if (_adGemDelegate != nil)
        [AdGem addEventListener:_adGemDelegate];

    AdGemConfiguration *config =
        [[AdGemConfiguration alloc] initWithAppId:createNSStringFrom(appId)
                                    frameworkName:createNSStringFrom(frameworkName)
                                 frameworkVersion:createNSStringFrom(frameworkVersion)
                              frameworkSdkVersion:createNSStringFrom(frameworkSdkVersion)];
    [AdGem initializeWithConfiguration:config];
    adGemRelease(config);
}

void _adgemClose() {
    [AdGem close];
}

void _adgemShowOfferwall() {
    [AdGem showOfferwall];
}

void _adgemSetPlayer(const char* playerId, int age, int gender, int level, long long placement,
                     bool hasCreatedAt, double createdAtEpochSeconds, bool isPayer, double iapTotalUsd,
                     const char* custom1, const char* custom2, const char* custom3,
                     const char* custom4, const char* custom5) {
    // Every builder method returns the same instance, so there is only one object to release.
    Builder *builder = [[Builder alloc] initWithPlayerId:createNSStringFrom(playerId)];

    if (age >= 0)
        builder = [builder age:age];

    builder = [builder gender:(gender == 0 ? AdGemGenderMale
                             : gender == 1 ? AdGemGenderFemale
                                           : AdGemGenderUnknown)];

    if (level >= 0)
        builder = [builder level:level];

    if (placement >= 0)
        builder = [builder placement:(NSInteger)placement];

    // The instant crosses, not a formatted string: the SDK renders it as UTC itself.
    if (hasCreatedAt)
        builder = [builder createdAt:[NSDate dateWithTimeIntervalSince1970:createdAtEpochSeconds]];

    builder = [builder isPayer:isPayer];

    if (iapTotalUsd >= 0)
        builder = [builder iapTotalUsd:iapTotalUsd];

    NSString *field1 = createNSStringFrom(custom1);
    if (field1.length > 0)
        builder = [builder customField1:field1];
    NSString *field2 = createNSStringFrom(custom2);
    if (field2.length > 0)
        builder = [builder customField2:field2];
    NSString *field3 = createNSStringFrom(custom3);
    if (field3.length > 0)
        builder = [builder customField3:field3];
    NSString *field4 = createNSStringFrom(custom4);
    if (field4.length > 0)
        builder = [builder customField4:field4];
    NSString *field5 = createNSStringFrom(custom5);
    if (field5.length > 0)
        builder = [builder customField5:field5];

    [AdGem setPlayer:[builder build]];

    adGemRelease(builder);
}

}

#pragma clang diagnostic pop
