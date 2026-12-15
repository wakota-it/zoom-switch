struct ProbeListener final : IZMToolSuiteProxyListener {
    std::atomic<int> auth{-1};
    std::atomic<bool> connected{false};
    void OnAuthResult(ZMToolSuiteProxyAuthResult eResult) override { auth = eResult; }
    void OnIPCConnectStatusChanged(ZMToolSuiteIPCConnectStatus eStatus, std::string errorMessage) override { connected = eStatus == IPC_STATUS_CONNECTED; }
    void OnUserStatusChanged(ZMToolSuiteUserList vUserList, ZMToolSuiteMeetingInstance eInstance) override {  }
    void OnMeetingStatusChanged(ZMToolSuiteProxy::ZMToolSuiteMeetingStatus status) override {  }
    void OnMeetingShareOptionsChanged(ZMToolSuiteShareOptions& options) override {  }
    void OnUserRaisedHand(ZMToolSuiteMeetingInstance eInstance, unsigned int iUserID) override {  }
    void OnUserLowerHand(ZMToolSuiteMeetingInstance eInstance, unsigned int iUserID) override {  }
    void OnRecordingStatusChanged(ZMToolSuiteMeetingInstance eInstance) override {  }
    void OnEmojiReactionReceived(unsigned int sender_id, SendEmojiReactionParam type, ZMToolSuiteMeetingInstance eInstance) override {  }
    void OnEmojiReactionReceivedInWebinar(IToolSuiteVector<WebinarEmojiContent>* emojiContents, ZMToolSuiteMeetingInstance eInstance) override {  }
    void OnEmojiFeedbackReceived(unsigned int sender_id, IPCFeedbackReactionType type, ZMToolSuiteMeetingInstance eInstance) override {  }
    void OnAllHandsLowered(ZMToolSuiteMeetingInstance eInstance) override {  }
    void OnGroupLayoutUpdate(ZMToolSuiteMeetingInstance eInstance) override {  }
    void OnMyVideoStatusChange(bool bVideoOn, ZMToolSuiteMeetingInstance eInstance) override {  }
    void OnStartShareAudio(ZMToolSuiteMeetingInstance eInstance) override {  }
    void OnStopShareAudio(ZMToolSuiteMeetingInstance eInstance) override {  }
    void OnStartViewAudio(unsigned int share_user_id, ZMToolSuiteMeetingInstance eInstance) override {  }
    void OnStopViewAudio(unsigned int share_user_id, ZMToolSuiteMeetingInstance eInstance) override {  }
    void OnShareSendStatusChanged(unsigned int nShareSourceUserID, bool bPaused, ZMToolSuiteMeetingInstance eInstance) override {  }
    void OnStartSendShare(ZMToolSuiteMeetingInstance eInstance) override {  }
    void OnStopSendShare(ZMToolSuiteMeetingInstance eInstance) override {  }
    void OnShareContentTypeChanged(ZMToolSuiteProxyShareContentType status, unsigned int userId, ZMToolSuiteMeetingInstance eInstance) override {  }
    void OnShareStatusChanged(unsigned int share_user_id, ZMToolSuiteShareStatus status, ZMToolSuiteMeetingInstance eInstance) override {  }
    void OnSharedVideoEnded(ZMToolSuiteMeetingInstance eInstance) override {  }
    void OnVideoFileSharePlayError(ZMToolSuiteProxySharePlayError error, ZMToolSuiteMeetingInstance eInstance) override {  }
    void OnMyAudioStatusChanged(bool bMuted, ZMToolSuiteMeetingInstance eInstance) override {  }
    void OnOriginalSoundStatusChange(bool bOn, ZMToolSuiteMeetingInstance eInstance) override {  }
    void OnUnreadChatCountChange(unsigned int count, ZMToolSuiteMeetingInstance eInstance) override {  }
    void OnChatWindowStatusChange(bool bOn, ZMToolSuiteMeetingInstance eInstance) override {  }
    void OnMeetingViewTypeChange(IPCMeetingViewType type, ZMToolSuiteMeetingInstance eInstance) override {  }
    void OnFullScreenStatusChange(bool bFullScreen, ZMToolSuitMonitorType monitorType, ZMToolSuiteMeetingInstance eInstance) override {  }
};
