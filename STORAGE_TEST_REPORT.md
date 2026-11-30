\# Storage drive detection test



\## Summary

The official LibreHardwareMonitor 0.9.6 release did not detect my NVMe drives. A source build at commit `9e2d677cefff5c614ecc38da88fbc447eb478e2a` detected both drives and reported their sensors correctly.



\## Drives tested

\- SAMSUNG MZVLQ1T0HALB-00000 — firmware FXV7000Q, NVMe 1.3

\- WDS100T3X0C-00SJG0 — firmware 111130WD, NVMe 1.3



\## Build environment and command

\- 64-bit Windows

\- Build command:

&#x20; `dotnet build .\\LibreHardwareMonitor.Windows.Forms\\LibreHardwareMonitor.Windows.Forms.csproj -c Release -p:Platform=x64`



\## Relevant source change

The tested source revision includes commit `c0ee111` (“Fix NVMe temperature sensors”), which updates the NVMe temperature-sensor lookup keys.



This file documents my test results. I did not make a code change.



