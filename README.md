# iDevice Control Pro 1.1

Windows-WLAN-Dashboard für iPhone und iPad.

## Funktionen
- Aktiven Netzwerkadapter, lokale IPv4-Adresse und Standard-Gateway anzeigen
- Automatische Aktualisierung alle 15 Sekunden
- Lokale Geräte aus der Windows-ARP-Nachbartabelle anzeigen (keine aktive Netzwerksuche)
- Verbindungstest: Router-Ping, DNS-Auflösung und HTTPS-Internetzugriff
- PC-IP in die Zwischenablage kopieren
- Windows-WLAN- und Netzwerk-Einstellungen öffnen
- AirPlay-Anleitung und Diagnoseprotokoll

## Wichtige technische Grenze
Diese App ist kein AirPlay-Empfänger. Windows empfängt AirPlay nicht standardmäßig. Für reine Bildschirmübertragung ist ein separater AirPlay-Empfänger für Windows nötig. iOS/iPadOS erlauben keine vollständige Maus-/Tastatur-Fernsteuerung über eine Windows-App, wenn auf dem Apple-Gerät nichts installiert und keine Apple-Freigabe erteilt wird.

## Datenschutz
Die App startet keine aktive Suche im Netzwerk und benötigt keine Administratorrechte. Sie liest nur die lokale Windows-ARP-Tabelle. Der Verbindungstest kontaktiert den lokalen Router, den DNS-Dienst und https://www.apple.com/library/test/success.html.

## Build
GitHub Actions baut die Windows-x64-EXE automatisch bei Änderungen an den Projektdateien oder manuell über **Actions → Build Windows EXE → Run workflow**. Das Ergebnis wird als Artifact zum Download bereitgestellt.
