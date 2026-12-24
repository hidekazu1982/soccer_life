' Checks for the request file. Runs agy-run.ps1 without showing a window.
Option Explicit
Dim fso, here, root
Set fso = CreateObject("Scripting.FileSystemObject")
here = fso.GetParentFolderName(WScript.ScriptFullName)
root = fso.GetParentFolderName(fso.GetParentFolderName(here))
If fso.FileExists(root & "\Builds\request-agy.run") Then
    CreateObject("WScript.Shell").Run "powershell.exe -NoProfile -ExecutionPolicy Bypass -File """ & here & "\agy-run.ps1""", 0, True
End If
