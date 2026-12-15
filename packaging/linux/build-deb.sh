#!/usr/bin/env bash
# Gera dist/battray_<versão>_amd64.deb. Precisa do .NET 10 SDK e do dpkg-deb.
set -euo pipefail
cd "$(dirname "$0")/../.."

version=$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' Directory.Build.props)
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
root="$work/root"

# O .NET vai junto: o pacote funciona mesmo onde o Ubuntu não oferece o .NET 10.
dotnet publish Battray.Linux -c Release -r linux-x64 --self-contained true \
    -p:PublishSingleFile=true -p:DebugType=none -o "$work/app"

install -d "$root/DEBIAN" "$root/usr/bin" "$root/usr/lib/battray"
install -m 755 "$work/app/battray" "$root/usr/lib/battray/"
install -m 644 "$work"/app/*.so "$root/usr/lib/battray/"
ln -s ../lib/battray/battray "$root/usr/bin/battray"
install -Dm 644 packaging/linux/battray.desktop "$root/usr/share/applications/battray.desktop"
install -Dm 644 docs/img/logo.png "$root/usr/share/icons/hicolor/128x128/apps/battray.png"
install -Dm 644 LICENSE "$root/usr/share/doc/battray/copyright"
chmod -R u=rwX,go=rX "$root"

cat > "$root/DEBIAN/control" <<CONTROL
Package: battray
Version: $version
Architecture: amd64
Maintainer: Dellabeneta Labs <85519685+dellabeneta@users.noreply.github.com>
Installed-Size: $(du -sk "$root/usr" | cut -f1)
Depends: libc6, libstdc++6, libgcc-s1, libfontconfig1, libudev1, libx11-6, libice6, libsm6, libxext6, libxfixes3, libxi6, libxrandr2, libxcursor1
Recommends: gnome-shell-extension-appindicator
Section: utils
Priority: optional
Homepage: https://github.com/dellabeneta/Battray
Description: Bateria do mouse e do teclado na bandeja
 Mostra na bandeja do sistema a bateria de teclados e mouses sem fio
 compatíveis, com um ícone por dispositivo.
CONTROL

mkdir -p dist
dpkg-deb --root-owner-group --build "$root" "dist/battray_${version}_amd64.deb"
