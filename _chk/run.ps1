. ./_chk/ui.ps1
$exe=(gi Super_ChatWpf/bin/Release/*/Super_ChatWpf.exe).FullName; $a=Start-App $exe; $wa=Win $a; Shot login
SetVal (Find $wa 'UsernameInput' 'id') 'Kenan'; Press (Find $wa 'HostButton' 'id'); Start-Sleep 2
$b=Start-App $exe; $wb=Win $b; SetVal (Find $wb 'UsernameInput' 'id') 'Leyla'; Press (Find $wb 'JoinButton' 'id'); Start-Sleep 2
Check ((Texts $wa) -like '*Leyla*') 'host sees Leyla'; Check ((Texts $wb) -like '*Kenan*') 'Leyla sees host'
SetVal (Find $wa 'MessageBoxInput' 'id') 'Salam Leyla'; Press (Find $wa 'Send'); Start-Sleep 1
Check ((Texts $wb) -like '*Salam Leyla*') 'message arrives'; $m=Find $wb 'MessageBoxInput' 'id'; $m.SetFocus(); [M]::SetForegroundWindow($b.MainWindowHandle)|Out-Null; $m.SetFocus(); Keys 'Aleykum{ENTER}'; Start-Sleep 1
Check ((Texts $wa) -like '*Aleykum*') 'enter sends back'; Shot chat
$a.CloseMainWindow()|Out-Null; Start-Sleep 2; Check ($a.HasExited) 'host closes'; Check ((Texts (Win $b)) -like '*Disconnected*') 'other side told'; Shot after; Done
