; IBRA FILES — ملف التثبيت
; برمجة وتطوير ابراهيم الخزرجي — IBRAPROGRAM
Unicode true
SetCompressor /SOLID lzma

!define APPNAME "IBRA FILES"
!define EXENAME "IBRA FILES.exe"
!ifndef VERSION
  !define VERSION "1.0.0"
!endif
!define PUBLISHER "IBRAPROGRAM - Ibrahim Al-Khazraji"
!define UNKEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\IbraFiles"

Name "${APPNAME}"
OutFile "..\dist\IBRA-FILES-Setup-${VERSION}.exe"
InstallDir "$LOCALAPPDATA\Programs\IBRA FILES"
InstallDirRegKey HKCU "Software\IbraFiles" "InstallDir"
RequestExecutionLevel user
BrandingText "IBRAPROGRAM - ibraprogram.netlify.app"
VIProductVersion "${VERSION}.0"
VIAddVersionKey /LANG=1033 "ProductName" "${APPNAME}"
VIAddVersionKey /LANG=1033 "CompanyName" "IBRAPROGRAM"
VIAddVersionKey /LANG=1033 "FileDescription" "${APPNAME} Setup"
VIAddVersionKey /LANG=1033 "FileVersion" "${VERSION}"
VIAddVersionKey /LANG=1033 "LegalCopyright" "(c) IBRAPROGRAM"

!include "MUI2.nsh"
!include "LogicLib.nsh"
!include "FileFunc.nsh"
!define MUI_ICON "icon.ico"
!define MUI_UNICON "icon.ico"
!define MUI_ABORTWARNING
!define MUI_FINISHPAGE_RUN
!define MUI_FINISHPAGE_RUN_FUNCTION LaunchApp
!define MUI_WELCOMEPAGE_TITLE "IBRA FILES ${VERSION}"

!insertmacro MUI_PAGE_WELCOME
!define MUI_PAGE_CUSTOMFUNCTION_LEAVE FixDir
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES

!insertmacro MUI_LANGUAGE "Arabic"
!insertmacro MUI_LANGUAGE "English"

Function .onInit
  ReadRegDWORD $R0 HKLM "SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full" "Release"
  ${If} $R0 < 528040
    MessageBox MB_OK|MB_ICONEXCLAMATION "IBRA FILES needs .NET Framework 4.8. Run Windows Update first.$\r$\nالبرنامج يحتاج NET Framework 4.8. حدّث الويندوز أول." /SD IDOK
    Abort
  ${EndIf}
  IfSilent skipLang
  !insertmacro MUI_LANGDLL_DISPLAY
  skipLang:
FunctionEnd

; مجلد خاص بالبرنامج دائماً، حتى إلغاء التثبيت ما يمسح ملفات غيره
Function FixDir
  ${GetFileName} "$INSTDIR" $R0
  ${If} $R0 != "IBRA FILES"
    StrCpy $R1 $INSTDIR 1 -1
    ${If} $R1 == "\"
      StrCpy $INSTDIR $INSTDIR -1
    ${EndIf}
    StrCpy $INSTDIR "$INSTDIR\IBRA FILES"
  ${EndIf}
FunctionEnd

; يسكّر البرنامج قبل النسخ. إذا taskkill العادي ما كدر يسكّره نطلب صلاحية (UAC) ونسكّره
!macro CloseApp
  IfFileExists "$INSTDIR\${EXENAME}" 0 +2
  nsExec::Exec '"$INSTDIR\${EXENAME}" --stop-agent'
  Sleep 400
  nsExec::Exec 'taskkill /F /IM "${EXENAME}"'
  Sleep 800
  StrCpy $R9 0
  ${Do}
    IfFileExists "$INSTDIR\${EXENAME}" 0 closeDone
    ClearErrors
    FileOpen $R8 "$INSTDIR\${EXENAME}" a
    IfErrors 0 closeOk
    IntOp $R9 $R9 + 1
    ${If} $R9 = 1
      ExecShellWait "runas" "$SYSDIR\taskkill.exe" '/F /IM "${EXENAME}"' SW_HIDE
      Sleep 1200
    ${ElseIf} $R9 > 6
      MessageBox MB_RETRYCANCEL|MB_ICONEXCLAMATION "IBRA FILES is still running. Close it, then press Retry.$\r$\nبرنامج IBRA FILES بعده شغّال. سكّره واضغط Retry." IDRETRY +2
      Abort
      StrCpy $R9 1
    ${Else}
      Sleep 700
    ${EndIf}
  ${Loop}
  closeOk:
  FileClose $R8
  closeDone:
!macroend

Section "Install"
  !insertmacro CloseApp
  SetOutPath "$INSTDIR"
  File /r /x shell-3 /x shell-3d "..\dist\app\*.*"
  ; إضافة القائمة ممكن يكون الويندوز مستخدمها، فإذا محجوزة تبقى نفسها
  SetOverwrite try
  SetOutPath "$INSTDIR\shell-3"
  File /nonfatal "..\dist\app\shell-3\*.*"
  SetOutPath "$INSTDIR\shell-3d"
  File /nonfatal "..\dist\app\shell-3d\*.*"
  SetOverwrite on
  SetOutPath "$INSTDIR"
  WriteUninstaller "$INSTDIR\Uninstall IBRA FILES.exe"
  CreateShortCut "$DESKTOP\${APPNAME}.lnk" "$INSTDIR\${EXENAME}"
  CreateDirectory "$SMPROGRAMS\IBRAPROGRAM"
  CreateShortCut "$SMPROGRAMS\IBRAPROGRAM\${APPNAME}.lnk" "$INSTDIR\${EXENAME}"
  CreateShortCut "$SMPROGRAMS\IBRAPROGRAM\Uninstall ${APPNAME}.lnk" "$INSTDIR\Uninstall IBRA FILES.exe"
  WriteRegStr HKCU "Software\IbraFiles" "InstallDir" "$INSTDIR"
  WriteRegStr HKCU "${UNKEY}" "DisplayName" "${APPNAME}"
  WriteRegStr HKCU "${UNKEY}" "DisplayVersion" "${VERSION}"
  WriteRegStr HKCU "${UNKEY}" "Publisher" "${PUBLISHER}"
  WriteRegStr HKCU "${UNKEY}" "DisplayIcon" "$INSTDIR\${EXENAME}"
  WriteRegStr HKCU "${UNKEY}" "UninstallString" '"$INSTDIR\Uninstall IBRA FILES.exe"'
  WriteRegStr HKCU "${UNKEY}" "URLInfoAbout" "https://ibraprogram.netlify.app/"
  WriteRegDWORD HKCU "${UNKEY}" "NoModify" 1
  WriteRegDWORD HKCU "${UNKEY}" "NoRepair" 1
  ; قائمة الزر اليمين وأيقونة الملفات (بحساب المستخدم فقط)
  ExecWait '"$INSTDIR\${EXENAME}" --register'
  ; زر القائمة الأولى بويندوز 11: يطلب «نعم» مرة وحدة أثناء التنصيب
  ExecWait '"$INSTDIR\${EXENAME}" --ensure-main'
  RMDir /r "$INSTDIR\shell-1"
  RMDir /r "$INSTDIR\shell-2"
  ; تحديث داخلي صامت: نعيد تشغيل البرنامج بعد التنصيب
  ${GetParameters} $R0
  ClearErrors
  ${GetOptions} $R0 "/UPDATE" $R1
  ${IfNot} ${Errors}
    ExecShell "open" '"$INSTDIR\${EXENAME}"'
  ${EndIf}
SectionEnd

Function LaunchApp
  ExecShell "open" '"$INSTDIR\${EXENAME}"'
FunctionEnd

Section "Uninstall"
  nsExec::Exec 'taskkill /F /IM "${EXENAME}"'
  Sleep 700
  ExecWait '"$INSTDIR\${EXENAME}" --unregister'
  Delete "$DESKTOP\${APPNAME}.lnk"
  Delete "$SMPROGRAMS\IBRAPROGRAM\${APPNAME}.lnk"
  Delete "$SMPROGRAMS\IBRAPROGRAM\Uninstall ${APPNAME}.lnk"
  RMDir "$SMPROGRAMS\IBRAPROGRAM"
  Sleep 1500
  RMDir /r /REBOOTOK "$INSTDIR"
  DeleteRegKey HKCU "${UNKEY}"
  DeleteRegKey HKCU "Software\IbraFiles"
SectionEnd
