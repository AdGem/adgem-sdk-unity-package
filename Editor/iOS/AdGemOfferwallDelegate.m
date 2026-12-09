#import "AdGemOfferwallDelegate.h"

/// Only the SDK's own domain carries an AdGemErrorCode, so anything else is reported as 0 and mapped
/// to Internal rather than read as though it were ours.
static NSInteger adGemErrorCode(NSError *error) {
    return [error.domain isEqualToString:[AdGem errorDomain]] ? error.code : 0;
}

@implementation AdGemOfferwallDelegate

- (void)offerwallLoadingFailedWithError:(NSError *)error {
    if (_onOfferwallFailed)
        _onOfferwallFailed(adGemErrorCode(error), error.localizedDescription ?: @"");
}

- (void)offerwallEvent:(AdGemEvent *)event {
    switch (event.kind) {
        case AdGemEventKindOfferwallOpened:
            if (_onOfferwallOpened)
                _onOfferwallOpened();
            break;

        case AdGemEventKindOfferwallClosed:
            if (_onOfferwallClosed)
                _onOfferwallClosed();
            break;

        case AdGemEventKindSessionFailed:
            if (_onSessionFailed)
                _onSessionFailed(adGemErrorCode(event.error), event.error.localizedDescription ?: @"");
            break;

        case AdGemEventKindRewardReceived:
            if (_onRewardReceived)
                _onRewardReceived(event.amount.integerValue, event.campaignId.longLongValue,
                                  event.user ?: @"", event.signature ?: @"", event.rewardRef ?: @"",
                                  event.source ?: @"");
            break;

        default:
            // The SDK adds kinds without notice; this version of the package has nothing to raise.
            break;
    }
}

@end
