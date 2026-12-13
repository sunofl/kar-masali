Unicode true
RequestExecutionLevel user
ManifestDPIAware true
ManifestSupportedOS Win10
SetCompressor /SOLID zlib
AllowSkipFiles off
CRCCheck force

!include "MUI2.nsh"

; Keep this identity and the installation path stable across updates and locales.
!define APPID "{16D3A142-3D36-499E-AB87-B703A977728A}"
!define ARP "Software\Microsoft\Windows\CurrentVersion\Uninstall\${APPID}"
!define RECORD "$INSTDIR\install.ini"
!ifdef TESTROOT
  !define APPDIR "${TESTROOT}\Programs\KarMasali"
  !define MENU "${TESTROOT}\Start"
  !define DESK "${TESTROOT}\Desktop"
!else
  !define APPDIR "$LOCALAPPDATA\Programs\KarMasali"
  !define MENU "$SMPROGRAMS"
  !define DESK "$DESKTOP"
!endif

Name "$(AppTitle)"
BrandingText "$(AppTitle)  ${VERSION}"
OutFile "${OUTPUT}"
InstallDir "${APPDIR}"
VIProductVersion "${FILEVERSION}"
VIAddVersionKey /LANG=1033 "ProductName" "Snow Tale"
VIAddVersionKey /LANG=1033 "FileDescription" "Snow Tale Setup"
VIAddVersionKey /LANG=1033 "FileVersion" "${FILEVERSION}"
VIAddVersionKey /LANG=1033 "ProductVersion" "${VERSION}"
VIAddVersionKey /LANG=1033 "LegalCopyright" ""
VIAddVersionKey /LANG=1055 "ProductName" "Kar Masalı"
VIAddVersionKey /LANG=1055 "FileDescription" "Kar Masalı Kurulumu"
VIAddVersionKey /LANG=1055 "FileVersion" "${FILEVERSION}"
VIAddVersionKey /LANG=1055 "ProductVersion" "${VERSION}"
VIAddVersionKey /LANG=1055 "LegalCopyright" ""

!define MUI_ICON "..\assets\KarMasali.ico"
!define MUI_UNICON "..\assets\KarMasali.ico"
!define MUI_WELCOMEFINISHPAGE_BITMAP "${ART}"
!define MUI_TEXTCOLOR 102D48
!define MUI_WELCOMEPAGE_TITLE "$(WelcomeTitle)"
!define MUI_WELCOMEPAGE_TEXT "$(WelcomeText)"
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_INSTFILES
!define MUI_FINISHPAGE_TITLE "$(Ready)"
!define MUI_FINISHPAGE_TEXT "$(Finished)"
!define MUI_FINISHPAGE_NOREBOOTSUPPORT
!define MUI_FINISHPAGE_RUN "$INSTDIR\KarMasali.exe"
!define MUI_FINISHPAGE_RUN_NOTCHECKED
!define MUI_FINISHPAGE_RUN_TEXT "$(Launch)"
!define MUI_FINISHPAGE_SHOWREADME
!define MUI_FINISHPAGE_SHOWREADME_NOTCHECKED
!define MUI_FINISHPAGE_SHOWREADME_TEXT "$(DesktopLink)"
!define MUI_FINISHPAGE_SHOWREADME_FUNCTION AddDesktop
!define MUI_PAGE_CUSTOMFUNCTION_SHOW FinishShow
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_UNPAGE_FINISH
!insertmacro MUI_LANGUAGE "English"
!insertmacro MUI_LANGUAGE "Turkish"

LangString AppTitle ${LANG_ENGLISH} "Snow Tale"
LangString AppTitle ${LANG_TURKISH} "Kar Masalı"
LangString WelcomeTitle ${LANG_ENGLISH} "Install Snow Tale"
LangString WelcomeTitle ${LANG_TURKISH} "Kar Masalı kurulumu"
LangString WelcomeText ${LANG_ENGLISH} "Let it snow on your desktop. Build snowmen on your windows and click the bulldozer to clear the taskbar.$\r$\n$\r$\nSetup adds Snow Tale to your Start menu for this account only. The app won’t start automatically with Windows.$\r$\n$\r$\nIf Snow Tale is running, exit it from the snowflake menu before continuing."
LangString WelcomeText ${LANG_TURKISH} "Masaüstüne kar yağsın. Pencerelerde kardan adam yap, görev çubuğunun üzerindeki karı buldozere tıklayarak temizle.$\r$\n$\r$\nKar Masalı yalnızca senin hesabında Başlat menüsüne eklenir. Windows açıldığında otomatik başlamaz.$\r$\n$\r$\nUygulama açıksa devam etmeden önce kar tanesi menüsünden Çıkış’ı seç."
LangString Ready ${LANG_ENGLISH} "Snow Tale is ready"
LangString Ready ${LANG_TURKISH} "Kar Masalı hazır"
LangString Finished ${LANG_ENGLISH} "Open Snow Tale from the Start menu whenever you want snow.$\r$\n$\r$\nRight-click the bulldozer or click the snowflake near the clock to build a snowman, adjust snowfall or exit."
LangString Finished ${LANG_TURKISH} "Kar yağmasını istediğinde Başlat menüsünden Kar Masalı’nı aç.$\r$\n$\r$\nKardan adam yapmak, yağışı ayarlamak veya çıkmak için buldozere sağ tıkla ya da saatin yanındaki kar tanesine tıkla."
LangString Launch ${LANG_ENGLISH} "Open Snow Tale now"
LangString Launch ${LANG_TURKISH} "Kar Masalı’nı şimdi aç"
LangString DesktopLink ${LANG_ENGLISH} "Create a desktop shortcut"
LangString DesktopLink ${LANG_TURKISH} "Masaüstü kısayolu oluştur"
LangString Conflict ${LANG_ENGLISH} "Setup found other files in $INSTDIR. Move them to a safe place before installing Snow Tale."
LangString Conflict ${LANG_TURKISH} "$INSTDIR klasöründe başka dosyalar var. Kar Masalı’nı kurmadan önce bu dosyaları güvenli bir yere taşı."
LangString Unavailable ${LANG_ENGLISH} "This version requires Windows 10 (1607 or later) or Windows 11 with .NET Framework 4.8."
LangString Unavailable ${LANG_TURKISH} "Bu sürüm için Windows 10 (1607 veya sonrası) ya da Windows 11 ve .NET Framework 4.8 gerekir."
LangString CloseApp ${LANG_ENGLISH} "Exit Snow Tale from the snowflake menu and try again."
LangString CloseApp ${LANG_TURKISH} "Kar tanesi menüsünden Çıkış’ı seç ve yeniden dene."
LangString SetupError ${LANG_ENGLISH} "Setup could not finish. Check that your account can write files to $INSTDIR and try again."
LangString SetupError ${LANG_TURKISH} "Kurulum tamamlanamadı. $INSTDIR klasörüne yazma iznini kontrol edip yeniden dene."

!macro Init
  SetShellVarContext current
  StrCpy $INSTDIR "${APPDIR}"
  !ifdef TESTROOT
    StrCpy $LANGUAGE "${TESTLANG}"
  !else
    System::Call 'kernel32::GetUserDefaultUILanguage() i.r0'
    IntOp $0 $0 & 1023
    StrCpy $LANGUAGE ${LANG_ENGLISH}
    StrCmp $0 31 0 +2
      StrCpy $LANGUAGE ${LANG_TURKISH}
  !endif
!macroend

Function .onInit
  !insertmacro Init
  !ifndef TESTROOT
    ReadRegStr $0 HKLM "SOFTWARE\Microsoft\Windows NT\CurrentVersion" "CurrentBuildNumber"
    ReadRegDWORD $1 HKLM "SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full" "Release"
    ${If} $0 < 14393
    ${OrIf} $1 < 528040
      MessageBox MB_ICONSTOP "$(Unavailable)" /SD IDOK
      Abort
    ${EndIf}
  !endif
  ; Never replace a portable copy or an unrelated uninstaller.
  ReadINIStr $0 "${RECORD}" "Install" "Id"
  ${If} $0 != "${APPID}"
  ${AndIf} ${FileExists} "$INSTDIR\*.*"
    MessageBox MB_ICONSTOP "$(Conflict)" /SD IDOK
    Abort
  ${EndIf}
FunctionEnd

Function un.onInit
  !insertmacro Init
  ReadINIStr $0 "${RECORD}" "Install" "Id"
  ${If} $0 != "${APPID}"
    MessageBox MB_ICONSTOP "$(Conflict)" /SD IDOK
    Abort
  ${EndIf}
FunctionEnd

; Never overwrite an existing link. Record the timestamp of each one created
; here so a replacement belonging to another program survives uninstallation.
!macro AddLink FOLDER KEY
  ${IfNot} ${FileExists} "${FOLDER}\$(AppTitle).lnk"
    CreateDirectory "${FOLDER}"
    CreateShortcut "${FOLDER}\$(AppTitle).lnk" "$INSTDIR\KarMasali.exe"
    GetFileTime "${FOLDER}\$(AppTitle).lnk" $0 $1
    WriteINIStr "${RECORD}" "Links" "${KEY}.$LANGUAGE" "$0.$1"
  ${EndIf}
!macroend

Function AddDesktop
  !insertmacro AddLink "${DESK}" "Desktop"
FunctionEnd

Function FinishShow
  ${If} ${FileExists} "${DESK}\$(AppTitle).lnk"
    ShowWindow $mui.FinishPage.ShowReadme ${SW_HIDE}
  ${EndIf}
FunctionEnd

Section "Install"
  ClearErrors
  SetOutPath "$INSTDIR"
  WriteINIStr "${RECORD}" "Install" "Id" "${APPID}"
  IfErrors failed
  File "..\KarMasali.exe"
  File "..\LICENSE"
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  IfErrors failed
  !ifndef TESTROOT
    WriteRegStr HKCU "${ARP}" "DisplayName" "$(AppTitle)"
    WriteRegStr HKCU "${ARP}" "DisplayVersion" "${VERSION}"
    WriteRegStr HKCU "${ARP}" "DisplayIcon" "$INSTDIR\KarMasali.exe"
    WriteRegStr HKCU "${ARP}" "InstallLocation" "$INSTDIR"
    WriteRegStr HKCU "${ARP}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
    WriteRegDWORD HKCU "${ARP}" "NoModify" 1
    WriteRegDWORD HKCU "${ARP}" "NoRepair" 1
    IfErrors failed
  !endif
  !insertmacro AddLink "${MENU}" "Start"
  !ifdef TESTROOT
    !ifdef TESTDESKTOP
      Call AddDesktop
    !endif
  !endif
  IfErrors failed
  Goto complete
failed:
  MessageBox MB_ICONSTOP "$(SetupError)" /SD IDOK
  Abort
complete:
SectionEnd

!macro RemoveLink FOLDER KEY LANG TITLE
  ReadINIStr $2 "${RECORD}" "Links" "${KEY}.${LANG}"
  ${If} $2 != ""
  ${AndIf} ${FileExists} "${FOLDER}\${TITLE}.lnk"
    GetFileTime "${FOLDER}\${TITLE}.lnk" $0 $1
    ${If} $2 == "$0.$1"
      Delete "${FOLDER}\${TITLE}.lnk"
    ${EndIf}
  ${EndIf}
!macroend

Section "Uninstall"
retry:
  ClearErrors
  Delete "$INSTDIR\KarMasali.exe"
  ${If} ${Errors}
    MessageBox MB_RETRYCANCEL|MB_ICONEXCLAMATION "$(CloseApp)" /SD IDCANCEL IDRETRY retry
    Abort
  ${EndIf}
  !insertmacro RemoveLink "${MENU}" "Start" ${LANG_ENGLISH} "Snow Tale"
  !insertmacro RemoveLink "${MENU}" "Start" ${LANG_TURKISH} "Kar Masalı"
  !insertmacro RemoveLink "${DESK}" "Desktop" ${LANG_ENGLISH} "Snow Tale"
  !insertmacro RemoveLink "${DESK}" "Desktop" ${LANG_TURKISH} "Kar Masalı"
  !ifndef TESTROOT
    DeleteRegKey HKCU "${ARP}"
  !endif
  Delete "${RECORD}"
  Delete "$INSTDIR\LICENSE"
  Delete "$INSTDIR\Uninstall.exe"
  RMDir "$INSTDIR"
SectionEnd
