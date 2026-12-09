#import "AdGemSdk/AdGemSdk-Swift.h"

/// The bridge's one receiver for the SDK. AdGemEventListener reports the wall opening and closing,
/// rewards and a failed session; AdGemDelegate is used only for why the wall could not be shown,
/// which no event carries.
@interface AdGemOfferwallDelegate : NSObject <AdGemDelegate, AdGemEventListener>

@property(nonatomic, copy) void (^onOfferwallFailed)(NSInteger code, NSString *message);
@property(nonatomic, copy) void (^onOfferwallOpened)(void);
@property(nonatomic, copy) void (^onOfferwallClosed)(void);
@property(nonatomic, copy) void (^onSessionFailed)(NSInteger code, NSString *message);
@property(nonatomic, copy) void (^onRewardReceived)(NSInteger amount, long long campaignId, NSString *user,
                                                    NSString *signature, NSString *rewardRef,
                                                    NSString *source);

@end
