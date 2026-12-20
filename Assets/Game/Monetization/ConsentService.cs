using System;
using UnityEngine;
using WhiskerSlope.Core;

namespace WhiskerSlope.Monetization
{
    /// Stub. Real flow (later): iOS App Tracking Transparency request (Unity iOS Support package: ATTrackingStatusBinding)
    /// then Google UMP / GDPR form, then ad SDK init. Always calls onDone.
    public sealed class ConsentService : IConsentService
    {
        public void EnsureConsent(Action onDone)
        {
            SaveData d = Services.Save.Data;
            if (!d.consentAsked)
            {
                // TODO(ios): ATT request here. TODO(eu): UMP consent form here.
                d.consentAsked = true;
                Services.Save.Save();
            }
            if (onDone != null) MainThread.Post(onDone);
        }
    }
}
