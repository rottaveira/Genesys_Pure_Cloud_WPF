// The real OAuth client ID is injected by the WPF host at runtime from the
// ignored appsettings.local.json file. Do not paste the real value here:
// this file is meant to be committed.
const GENESYS_CLIENT_ID = "__GENESYS_CLIENT_ID__";

var contactSearchCallback;

function postToHost(type, data, requestId) {
    window.parent.postMessage(JSON.stringify({
        type: type,
        requestId: requestId || null,
        data: data
    }), "*");
}

function subscribeToGenesys(subscriptions) {
    var mapped = (subscriptions || []).map(function (subscription) {
        var item = {
            type: subscription.type,
            callback: function (category, data) {
                postToHost("subscriptionEvent", {
                    subscriptionType: subscription.type,
                    category: category,
                    data: data
                });
            }
        };

        if (subscription.categories && subscription.categories.length > 0) {
            item.categories = subscription.categories;
        }

        return item;
    });

    window.PureCloud.subscribe(mapped);
}

function invokeAction(message) {
    var data = message.data || {};
    var requestId = message.requestId || null;

    switch (message.type) {
        case "addAssociation":
            window.PureCloud.addAssociation(data);
            break;

        case "addTransferContext":
            window.PureCloud.addTransferContext(data);
            break;

        case "clickToDial":
            window.PureCloud.clickToDial(data);
            break;

        case "subscribe":
            subscribeToGenesys(data.subscriptions || data);
            break;

        case "interactionAddCustomAttributes":
        case "addAttribute": 
            window.PureCloud.Interaction.addCustomAttributes(data);
            break;

        case "interactionUpdateState":
        case "updateInteractionState": 
            window.PureCloud.Interaction.updateState(data);
            break;

        case "interactionChatGetTranscript":
            window.PureCloud.Interaction.Chat.getTranscript({
                interactionId: data.interactionId,
                callback: function (transcript) {
                    postToHost("actionResult", {
                        method: "Interaction.Chat.getTranscript",
                        result: transcript
                    }, requestId);
                }
            });
            break;

        case "interactionMessageGetTranscript":
            window.PureCloud.Interaction.Message.getTranscript({
                interactionId: data.interactionId,
                callback: function (transcript) {
                    postToHost("actionResult", {
                        method: "Interaction.Message.getTranscript",
                        result: transcript
                    }, requestId);
                }
            });
            break;

        case "workitemUpdateState":
            window.PureCloud.Workitem.updateState(data);
            break;

        case "userGetAuthToken":
            window.PureCloud.User.getAuthToken(function (token) {
                postToHost("authTokenResult", {
                    method: "User.getAuthToken",
                    token: token
                }, requestId);
            });
            break;

        case "userSetView":
        case "setView": 
            window.PureCloud.User.setView(data);
            break;

        case "userUpdateStatus":
        case "updateUserStatus": 
            window.PureCloud.User.updateStatus(
                typeof data === "string" ? data : data.id);
            break;

        case "userNotificationNotifyUser":
        case "sendCustomNotification":
            window.PureCloud.User.Notification.notifyUser(data);
            break;

        case "userNotificationSetAudioConfiguration":
        case "updateAudioConfiguration": 
            window.PureCloud.User.Notification.setAudioConfiguration(data);
            break;

        case "sendContactSearch":
            if (!contactSearchCallback) {
                throw new Error("No pending contactSearch callback.");
            }
            contactSearchCallback(data);
            contactSearchCallback = null;
            break;

        default:
            throw new Error("Unknown WPF command: " + message.type);
    }

    postToHost("actionInvoked", {
        method: message.type
    }, requestId);
}

window.Framework = {
    config: {
        name: "ExampleGitHubApp",
        dedicatedLoginWindow: true,
        clientIds: {
            'mypurecloud.ie': GENESYS_CLIENT_ID,
            'mypurecloud.com': GENESYS_CLIENT_ID,
            'use2.us-gov-pure.cloud': GENESYS_CLIENT_ID,
            'usw2.pure.cloud': GENESYS_CLIENT_ID,
            'cac1.pure.cloud': GENESYS_CLIENT_ID,
            'sae1.pure.cloud': GENESYS_CLIENT_ID,
            'mxc1.pure.cloud': GENESYS_CLIENT_ID,
            'mypurecloud.de': GENESYS_CLIENT_ID,
            'euw2.pure.cloud': GENESYS_CLIENT_ID,
            'euc2.pure.cloud': GENESYS_CLIENT_ID,
            'edee1.eusc-pure.cloud': GENESYS_CLIENT_ID,
            'mec1.pure.cloud': GENESYS_CLIENT_ID,
            'aps1.pure.cloud': GENESYS_CLIENT_ID,
            'mypurecloud.jp': GENESYS_CLIENT_ID,
            'apne2.pure.cloud': GENESYS_CLIENT_ID,
            'apne3.pure.cloud': GENESYS_CLIENT_ID,
            'apse1.pure.cloud': GENESYS_CLIENT_ID,
            'mypurecloud.com.au': GENESYS_CLIENT_ID
        },
        customInteractionAttributes: ['PT_URLPop', 'PT_SearchValue', 'PT_TransferContext'],
        settings: {
            embedWebRTCByDefault: true,
            hideWebRTCPopUpOption: false,
            enableCallLogs: true,
            enableTransferContext: true,
            hideCallLogSubject: true,
            hideCallLogContact: false,
            hideCallLogRelation: false,
            dedicatedLoginWindow: true,
            searchTargets: ['people', 'queues', 'frameworkcontacts'],
            theme: {
                primary: '#d4cebd',
                text: '#123'
            }
        }
    },

    initialSetup: function () {
        subscribeToGenesys([
            { type: 'Interaction' },
            { type: 'UserAction' },
            { type: 'Notification' },
            { type: 'Workitem', categories: ['added', 'updated', 'removed'] }
        ]);

        window.addEventListener("message", function (event) {
            var message;

            try {
                message = typeof event.data === "string"
                    ? JSON.parse(event.data)
                    : event.data;
            } catch {
                return;
            }

            if (!message || !message.type) {
                return;
            }

            try {
                invokeAction(message);
            } catch (error) {
                postToHost("actionError", {
                    method: message.type,
                    message: error && error.message ? error.message : String(error)
                }, message.requestId || null);
            }
        });

        postToHost("frameworkReady", {
            subscriptions: ["Interaction", "UserAction", "Notification", "Workitem"]
        });
    },

    screenPop: function (searchString, interaction) {
        postToHost("screenPop", {
            searchString: searchString,
            interaction: interaction
        });
    },

    processCallLog: function (callLog, interaction, eventName, onSuccess, onFailure) {
        postToHost("processCallLog", {
            callLog: callLog,
            interaction: interaction,
            eventName: eventName
        });

        // POC behavior: acknowledge the interaction log immediately.
        // Replace this with the CRM/WPF persistence result in production.
        onSuccess({
            id: callLog.id || Date.now()
        });
    },

    openCallLog: function (callLog, interaction) {
        postToHost("openCallLog", {
            callLog: callLog,
            interaction: interaction
        });
    },

    contactSearch: function (searchString, onSuccess, onFailure) {
        contactSearchCallback = onSuccess;
        postToHost("contactSearch", {
            searchString: searchString
        });
    }
};
