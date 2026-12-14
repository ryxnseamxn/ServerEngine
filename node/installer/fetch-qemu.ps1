# Downloads the pinned QEMU for Windows build (Stefan Weil's, https://qemu.weilnetz.de) and keeps only what the node
# VM needs: the x86_64 emulator, qemu-img, their DLLs and the firmware for a q35 machine with virtio-net.
# Usage: pwsh fetch-qemu.ps1 <out-dir>
param([Parameter(Mandatory)] [string] $Out)
$ErrorActionPreference = 'Stop'

$url = 'https://qemu.weilnetz.de/w64/2026/qemu-w64-setup-20261211.exe'
$sha512 = '7a4b005ee160fcc2cc9a5003836397de702cde2e7722847da2eaf29db8c23772d5f2656e292915c82de8b036a5bc7c82b9e8e656f7feac991fad7d681baa7460'
$firmware = 'bios-256k.bin', 'vgabios-stdvga.bin', 'efi-virtio.rom', 'kvmvapic.bin'

$work = Join-Path ([IO.Path]::GetTempPath()) "qemu-$([guid]::NewGuid())"
New-Item -ItemType Directory $work | Out-Null
try {
    $setup = Join-Path $work 'qemu-setup.exe'
    Invoke-WebRequest $url -OutFile $setup
    if ((Get-FileHash $setup -Algorithm SHA512).Hash -ne $sha512) { throw "QEMU download doesn't match its SHA-512" }

    # The setup is an NSIS installer; 7-Zip unpacks it without running it.
    $full = Join-Path $work 'full'
    & 7z x -y "-o$full" $setup | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "7z exited with $LASTEXITCODE" }

    New-Item -ItemType Directory "$Out\share" -Force | Out-Null
    Copy-Item "$full\qemu-system-x86_64.exe", "$full\qemu-img.exe", "$full\COPYING", "$full\COPYING.LIB", "$full\*.dll" $Out
    foreach ($f in $firmware) { Copy-Item "$full\share\$f" "$Out\share" }
    Set-Content "$Out\SOURCE.txt" "QEMU for Windows, $url`r`nSource code: https://qemu.weilnetz.de/w64/2026/ and https://gitlab.com/qemu-project/qemu`r`nLicense: GPL-2.0 (COPYING) and LGPL-2.1 (COPYING.LIB)"
}
finally {
    Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue
}
