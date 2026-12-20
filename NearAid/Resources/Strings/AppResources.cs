using System.Globalization;
using System.Resources;

namespace NearAid.Resources.Strings;

/// <summary>
/// Hand-written accessor for AppResources.resx / AppResources.ar.resx.
/// Every key in the .resx needs one property here (same name), so XAML can use
/// {x:Static res:AppResources.KeyName}.
/// Assumes the project's RootNamespace is "NearAid" (the .resx lives in Resources/Strings).
/// </summary>
public static class AppResources
{
    private static readonly ResourceManager Manager =
        new("NearAid.Resources.Strings.AppResources", typeof(AppResources).Assembly);

    public static CultureInfo Culture { get; set; } = new("en");

    private static string Get(string key) =>
        Manager.GetString(key, Culture) ?? key;

    public static string Common_Close => Get(nameof(Common_Close));

    public static string Field_Phone => Get(nameof(Field_Phone));
    public static string Field_Name => Get(nameof(Field_Name));
    public static string Field_Email => Get(nameof(Field_Email));
    public static string Field_EmailOrPhone => Get(nameof(Field_EmailOrPhone));
    public static string Field_Password => Get(nameof(Field_Password));
    public static string Field_DateOfBirth => Get(nameof(Field_DateOfBirth));

    public static string SignUp_Title => Get(nameof(SignUp_Title));
    public static string SignUp_AlreadyRegistered => Get(nameof(SignUp_AlreadyRegistered));
    public static string SignUp_SignInLink => Get(nameof(SignUp_SignInLink));
    public static string SignUp_Submit => Get(nameof(SignUp_Submit));

    public static string SignIn_Title => Get(nameof(SignIn_Title));
    public static string SignIn_NoAccount => Get(nameof(SignIn_NoAccount));
    public static string SignIn_SignUpLink => Get(nameof(SignIn_SignUpLink));
    public static string SignIn_Submit => Get(nameof(SignIn_Submit));

    public static string Auth_Title => Get(nameof(Auth_Title));
    public static string Auth_ScanId => Get(nameof(Auth_ScanId));
    public static string Auth_Certifications => Get(nameof(Auth_Certifications));
    public static string Auth_SkillTest => Get(nameof(Auth_SkillTest));
    public static string Auth_Submit => Get(nameof(Auth_Submit));

    public static string Help_RequestMedic => Get(nameof(Help_RequestMedic));
    public static string Help_RequestHint => Get(nameof(Help_RequestHint));

    public static string Request_Title => Get(nameof(Request_Title));
    public static string Request_CallNoticeDetail => Get(nameof(Request_CallNoticeDetail));
    public static string Request_CallAmbulanceButton => Get(nameof(Request_CallAmbulanceButton));
    public static string Request_DisclaimerTitle => Get(nameof(Request_DisclaimerTitle));
    public static string Request_DisclaimerBody => Get(nameof(Request_DisclaimerBody));
    public static string Request_AcceptDisclaimer => Get(nameof(Request_AcceptDisclaimer));
    public static string Request_EmergencyType => Get(nameof(Request_EmergencyType));
    public static string Request_TypeBreathing => Get(nameof(Request_TypeBreathing));
    public static string Request_TypeInjury => Get(nameof(Request_TypeInjury));
    public static string Request_TypeUnconscious => Get(nameof(Request_TypeUnconscious));
    public static string Request_TypeOther => Get(nameof(Request_TypeOther));
    public static string Request_Send => Get(nameof(Request_Send));
    public static string Request_Cancel => Get(nameof(Request_Cancel));
    public static string Request_GettingLocation => Get(nameof(Request_GettingLocation));
    public static string Request_LocationPermissionRequired => Get(nameof(Request_LocationPermissionRequired));
    public static string Request_LocationUnavailable => Get(nameof(Request_LocationUnavailable));
    public static string Request_HelpRequested => Get(nameof(Request_HelpRequested));
    public static string Request_Failed => Get(nameof(Request_Failed));
    public static string Request_CouldNotOpenDialer => Get(nameof(Request_CouldNotOpenDialer));
    public static string Request_Cancelled => Get(nameof(Request_Cancelled));
    public static string Help_Bystander => Get(nameof(Help_Bystander));
    public static string Help_Medic => Get(nameof(Help_Medic));

    public static string Medic_Title => Get(nameof(Medic_Title));
    public static string Medic_ProfileDescription => Get(nameof(Medic_ProfileDescription));
    public static string Medic_MapPlaceholder => Get(nameof(Medic_MapPlaceholder));

    public static string Alert_Title => Get(nameof(Alert_Title));
    public static string Alert_Distance => Get(nameof(Alert_Distance));
    public static string Alert_EstimatedTime => Get(nameof(Alert_EstimatedTime));
    public static string Alert_Accept => Get(nameof(Alert_Accept));
    public static string Alert_Decline => Get(nameof(Alert_Decline));

    public static string Medic_AlertIncoming => Get(nameof(Medic_AlertIncoming));
    public static string Medic_AlertDistance => Get(nameof(Medic_AlertDistance));
    public static string Medic_AlertElapsed => Get(nameof(Medic_AlertElapsed));
    public static string Medic_AlertAccepted => Get(nameof(Medic_AlertAccepted));
    public static string Medic_AlertDeclined => Get(nameof(Medic_AlertDeclined));
    public static string Medic_AlertNoLongerActive => Get(nameof(Medic_AlertNoLongerActive));
    public static string Medic_AlertAlreadyTaken => Get(nameof(Medic_AlertAlreadyTaken));
    public static string Medic_AlertCancelled => Get(nameof(Medic_AlertCancelled));
    public static string Medic_SimulateAlert => Get(nameof(Medic_SimulateAlert));
    public static string Medic_SimulateTaken => Get(nameof(Medic_SimulateTaken));
    public static string Medic_SimulateCancelled => Get(nameof(Medic_SimulateCancelled));

    public static string Profile_Back => Get(nameof(Profile_Back));
    public static string Profile_Title => Get(nameof(Profile_Title));
    public static string Profile_Settings => Get(nameof(Profile_Settings));
    public static string Profile_Accessibility => Get(nameof(Profile_Accessibility));
    public static string Profile_Available => Get(nameof(Profile_Available));
    public static string Profile_AddCertifications => Get(nameof(Profile_AddCertifications));
    public static string Profile_Skill1 => Get(nameof(Profile_Skill1));
    public static string Profile_Skill2 => Get(nameof(Profile_Skill2));
    public static string Profile_PastAlerts => Get(nameof(Profile_PastAlerts));
    public static string Profile_Emergency1 => Get(nameof(Profile_Emergency1));
    public static string Profile_Emergency2 => Get(nameof(Profile_Emergency2));
    public static string Profile_AvailableUntil => Get(nameof(Profile_AvailableUntil));

    // Module C – Emergency alert lifecycle status strings
    public static string Status_CallAmbulanceNotice => Get(nameof(Status_CallAmbulanceNotice));
    public static string Status_CallAmbulance => Get(nameof(Status_CallAmbulance));
    public static string Status_Searching => Get(nameof(Status_Searching));
    public static string Status_SearchingDetail => Get(nameof(Status_SearchingDetail));
    public static string Status_MedicCancelled => Get(nameof(Status_MedicCancelled));
    public static string Status_MedicCancelledDetail => Get(nameof(Status_MedicCancelledDetail));
    public static string Status_Accepted => Get(nameof(Status_Accepted));
    public static string Status_AcceptedDetail => Get(nameof(Status_AcceptedDetail));
    public static string Status_EnRoute => Get(nameof(Status_EnRoute));
    public static string Status_EnRouteDetail => Get(nameof(Status_EnRouteDetail));
    public static string Status_Arrived => Get(nameof(Status_Arrived));
    public static string Status_ArrivedDetail => Get(nameof(Status_ArrivedDetail));
    public static string Status_Cancel => Get(nameof(Status_Cancel));
    public static string Status_FalseAlarm => Get(nameof(Status_FalseAlarm));

    public static string Status_MedicDefaultName => Get(nameof(Status_MedicDefaultName));
    public static string Status_Closed => Get(nameof(Status_Closed));
    public static string Status_ClosedDetail => Get(nameof(Status_ClosedDetail));
    public static string Status_MapPlaceholderTitle => Get(nameof(Status_MapPlaceholderTitle));
    public static string Status_MapPlaceholderBody => Get(nameof(Status_MapPlaceholderBody));
    public static string Status_CancelConfirmTitle => Get(nameof(Status_CancelConfirmTitle));
    public static string Status_CancelConfirmBody => Get(nameof(Status_CancelConfirmBody));
    public static string Status_YesCancel => Get(nameof(Status_YesCancel));
    public static string Status_NoKeep => Get(nameof(Status_NoKeep));
    public static string Status_FalseAlarmConfirmTitle => Get(nameof(Status_FalseAlarmConfirmTitle));
    public static string Status_FalseAlarmConfirmBody => Get(nameof(Status_FalseAlarmConfirmBody));
    public static string Status_YesReport => Get(nameof(Status_YesReport));

    public static string MedicStatus_Title => Get(nameof(MedicStatus_Title));
    public static string MedicStatus_Accepted => Get(nameof(MedicStatus_Accepted));
    public static string MedicStatus_EnRoute => Get(nameof(MedicStatus_EnRoute));
    public static string MedicStatus_Arrived => Get(nameof(MedicStatus_Arrived));
    public static string MedicStatus_Close => Get(nameof(MedicStatus_Close));

    public static string MedicStatus_LocationPlaceholder => Get(nameof(MedicStatus_LocationPlaceholder));
    public static string MedicStatus_EnRouteConfirmed => Get(nameof(MedicStatus_EnRouteConfirmed));
    public static string MedicStatus_ArrivedConfirmed => Get(nameof(MedicStatus_ArrivedConfirmed));
    public static string MedicStatus_CancelNoPenalty => Get(nameof(MedicStatus_CancelNoPenalty));
    public static string MedicStatus_CancelTitle => Get(nameof(MedicStatus_CancelTitle));
    public static string MedicStatus_CancelBody => Get(nameof(MedicStatus_CancelBody));
    public static string MedicStatus_CancelConfirm => Get(nameof(MedicStatus_CancelConfirm));
    public static string MedicStatus_AlertEndedTitle => Get(nameof(MedicStatus_AlertEndedTitle));
    public static string MedicStatus_BackToAlerts => Get(nameof(MedicStatus_BackToAlerts));
    public static string MedicStatus_ActionFailed => Get(nameof(MedicStatus_ActionFailed));
    public static string Account_BystanderBadge => Get(nameof(Account_BystanderBadge));
    public static string Account_MedicBadge => Get(nameof(Account_MedicBadge));
    public static string Profile_SignOut => Get(nameof(Profile_SignOut));
    public static string Medic_CheckAlerts => Get(nameof(Medic_CheckAlerts));
    public static string Medic_NoIncomingAlerts => Get(nameof(Medic_NoIncomingAlerts));

    public static string Settings_Title => Get(nameof(Settings_Title));
    public static string Settings_Appearance => Get(nameof(Settings_Appearance));
    public static string Settings_LightMode => Get(nameof(Settings_LightMode));
    public static string Settings_DarkMode => Get(nameof(Settings_DarkMode));
    public static string Settings_SwitchToDark => Get(nameof(Settings_SwitchToDark));
    public static string Settings_SwitchToLight => Get(nameof(Settings_SwitchToLight));
    public static string Settings_Language => Get(nameof(Settings_Language));
    public static string Settings_LanguageArabic => Get(nameof(Settings_LanguageArabic));
    public static string Settings_EmergencyNumber => Get(nameof(Settings_EmergencyNumber));
    public static string Settings_PushNotifications => Get(nameof(Settings_PushNotifications));
    public static string Settings_AlertSound => Get(nameof(Settings_AlertSound));
    public static string Settings_About => Get(nameof(Settings_About));
    public static string Settings_Save => Get(nameof(Settings_Save));
    public static string Settings_Saved => Get(nameof(Settings_Saved));

    public static string Schedule_Title => Get(nameof(Schedule_Title));
    public static string Schedule_QuietHours => Get(nameof(Schedule_QuietHours));
    public static string Schedule_Description => Get(nameof(Schedule_Description));
    public static string Schedule_From => Get(nameof(Schedule_From));
    public static string Schedule_Until => Get(nameof(Schedule_Until));
    public static string Schedule_AccessibilityTitle => Get(nameof(Schedule_AccessibilityTitle));
    public static string Schedule_AccessibilityBody => Get(nameof(Schedule_AccessibilityBody));
    public static string Schedule_Save => Get(nameof(Schedule_Save));

    public static string SignUp_IAmA => Get(nameof(SignUp_IAmA));
    public static string Profile_UploadHint => Get(nameof(Profile_UploadHint));

    public static string MedicStatus_Navigate => Get(nameof(MedicStatus_Navigate));
    public static string MedicStatus_RefreshRoute => Get(nameof(MedicStatus_RefreshRoute));
    public static string MedicStatus_Walk => Get(nameof(MedicStatus_Walk));
    public static string MedicStatus_Drive => Get(nameof(MedicStatus_Drive));
    public static string MedicStatus_LocationUnavailable => Get(nameof(MedicStatus_LocationUnavailable));
    public static string MedicStatus_MapLaunchFailed => Get(nameof(MedicStatus_MapLaunchFailed));
}
