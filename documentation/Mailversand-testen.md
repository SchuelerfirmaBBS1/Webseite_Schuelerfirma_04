# Mailversand mit Mailpit testen

Diese Anleitung testet den Versand der Benachrichtigungsmails zu Kontaktanfragen (#16) gegen einen echten, aber lokalen Mailserver. [Mailpit](https://mailpit.axllent.org/) nimmt jede Mail an, stellt sie aber nie zu, sondern zeigt sie im Browser unter http://localhost:8025 an.

Du kopierst nur Befehle ins Terminal und klickst dich dann durch die Swagger UI und durch Mailpit. Kontaktanfragen schickst du wie ein Besucher über den öffentlichen Endpunkt des Kontaktformulars ab (#15): mit dem Hilfsbefehl `neue_anfrage` oder in der Swagger UI über `POST /api/public/contact-requests`.

**Zwei Varianten** (in Schritt 2 und 3 auswählen):

| Variante | Was sie prüft |
| --- | --- |
| **A: ohne Verschlüsselung** | Verbindung, Absender, `Reply-To`, Mailtext, Wiederholungen. Schnell eingerichtet. |
| **B: STARTTLS mit Anmeldung** | Dasselbe wie A, aber wie auf dem Server: verschlüsselte Verbindung, Prüfung des Zertifikats, Anmeldung mit Benutzer und Passwort. Braucht einmal `sudo`. |

Die automatischen Tests gegen Mailpit decken dasselbe ab und laufen mit `dotnet test --filter SmtpEmailSenderTests` (Podman-Einrichtung im README unter „Tests“).

## 1. Vorbereitung

Alle Befehle im **Repo-Root** ausführen.

```bash
podman compose up -d                                     # MySQL aus compose.yaml (läuft sie schon, passiert nichts)
dotnet ef database update --project backend/src/Schuelerfirma.Api
```

`ConnectionStrings:Default` und der erste Admin (`Bootstrap:*`) müssen eingerichtet sein, siehe README „Datenbank einrichten“ und „Ersten Admin einrichten“.

**Hilfsbefehle** für das Terminal. Sie gelten nur in diesem Terminalfenster; in einem neuen Fenster erneut einfügen.

```bash
sfsql() { podman exec -i webseite_schuelerfirma_04-mysql-1 mysql --default-character-set=utf8mb4 --table -u schuelerfirma_app -pdevelopment-password schuelerfirma -e "$1"; }
neue_anfrage() {
  local jar=$(mktemp) api=https://localhost:7205
  curl -sk -c "$jar" -o /dev/null "$api/api/auth/csrf"
  curl -sk -b "$jar" -o /dev/null -w "HTTP %{http_code}\n" -X POST "$api/api/public/contact-requests" \
    -H "Content-Type: application/json" -H "X-XSRF-TOKEN: $(awk '$6 == "XSRF-TOKEN" { print $7 }' "$jar")" \
    --data "{\"firstName\": \"Erika\", \"lastName\": \"Mustermann\", \"email\": \"erika@example.test\", \"subject\": \"${1:-Frage zum Kiosk}\", \"message\": \"Habt ihr morgen geöffnet?\\nViele Grüße aus Lüneburg\", \"website\": \"\"}"
  rm -f "$jar"
}
mailstatus() { sfsql "SELECT ContactRequestId AS id, Status, AttemptCount AS versuche, NextAttemptAt AS naechster_versuch_utc, LastError FROM ContactRequestEmails ORDER BY ContactRequestId;"; }
```

- `neue_anfrage` schickt eine Kontaktanfrage ab wie ein Besucher (erst CSRF-Token holen, dann absenden) und zeigt `HTTP 202`; `neue_anfrage "Eigener Betreff"` mit eigenem Betreff. Die API muss dafür laufen (Schritt 4). `-k`, weil curl das Entwicklungszertifikat der API nicht kennt.
- `mailstatus` zeigt den Versandstatus aller Mails, wie `GET /api/admin/contact-request-emails` in der Swagger UI.
- Die Warnung `Using a password on the command line interface can be insecure` ist hier egal: Es ist das Entwicklungspasswort aus `compose.yaml`.
- Heißt dein MySQL-Container anders, zeigt `podman ps` den Namen; dann `webseite_schuelerfirma_04-mysql-1` in `sfsql` ersetzen.

## 2. Mailpit starten

Ein schon laufendes Mailpit wird dabei ersetzt.

### Variante A: ohne Verschlüsselung

```bash
podman rm -f mailpit 2>/dev/null
podman run -d --name mailpit -p 127.0.0.1:1025:1025 -p 127.0.0.1:8025:8025 docker.io/axllent/mailpit:v1.35.0
```

### Variante B: STARTTLS mit Anmeldung

Mailpit bekommt ein selbst signiertes Zertifikat für `localhost` und akzeptiert nur noch verschlüsselte Verbindungen mit dem Login `webseite` / `mailpit-test`. Damit die API dem Zertifikat vertraut, kommt es (nur für den Test) in die vertrauenswürdigen Zertifikate des Systems; Schritt 6 entfernt es wieder.

```bash
mkdir -p "$HOME/mailpit-test" && cd "$HOME/mailpit-test"
openssl req -x509 -newkey rsa:2048 -nodes -days 30 -keyout key.pem -out cert.pem \
  -subj "/CN=localhost" -addext "subjectAltName=DNS:localhost"
chmod 644 key.pem                                        # nur ein Testschlüssel; Mailpit im Container muss ihn lesen
sudo cp cert.pem /etc/pki/ca-trust/source/anchors/mailpit-test.pem && sudo update-ca-trust
cd -

podman rm -f mailpit 2>/dev/null
podman run -d --name mailpit -p 127.0.0.1:1025:1025 -p 127.0.0.1:8025:8025 \
  -v "$HOME/mailpit-test:/certs:ro,Z" \
  -e MP_SMTP_TLS_CERT=/certs/cert.pem -e MP_SMTP_TLS_KEY=/certs/key.pem \
  -e MP_SMTP_REQUIRE_STARTTLS=true -e MP_SMTP_AUTH="webseite:mailpit-test" \
  docker.io/axllent/mailpit:v1.35.0
```

Danach http://localhost:8025 im Browser öffnen: Mailpit zeigt einen leeren Posteingang.

## 3. API konfigurieren

Die Einstellungen kommen in die user-secrets der API.

```bash
cd backend/src/Schuelerfirma.Api
dotnet user-secrets set "Smtp:Host" "localhost"
dotnet user-secrets set "Smtp:Port" "1025"
dotnet user-secrets set "Smtp:From" "webseite@schuelerfirma.test"
# Kürzere Wartezeiten für den Test: neue Mails nach höchstens 5 s, Wiederholungen nach 10 s und 40 s, nach 3 Versuchen "Failed"
dotnet user-secrets set "Email:Outbox:PollInterval" "00:00:05"
dotnet user-secrets set "Email:Outbox:RetryDelay" "00:00:10"
dotnet user-secrets set "Email:Outbox:MaxAttempts" "3"
# Mehr als die 10 Anfragen in 10 Minuten, die das Kontaktformular sonst pro IP annimmt
dotnet user-secrets set "RateLimiting:Contact:PermitLimit" "100"
```

Dann **eine** der beiden Varianten:

```bash
# Variante A
dotnet user-secrets set "Smtp:Security" "None"           # nur in Development erlaubt
dotnet user-secrets remove "Smtp:Username"; dotnet user-secrets remove "Smtp:Password"
```

```bash
# Variante B
dotnet user-secrets set "Smtp:Security" "StartTls"
dotnet user-secrets set "Smtp:Username" "webseite"
dotnet user-secrets set "Smtp:Password" "mailpit-test"
```

Die API liest diese Werte nur beim Start. Nach jeder Änderung die API neu starten (Schritt 4).

## 4. API starten und in der Swagger UI anmelden

```bash
dotnet run          # weiterhin in backend/src/Schuelerfirma.Api
```

Das Terminal zeigt ab jetzt das Log der API. Für die Hilfsbefehle ein **zweites Terminal** öffnen, dort in den Repo-Root wechseln und die Hilfsbefehle aus Schritt 1 erneut einfügen.

In der Swagger UI unter https://localhost:7205/swagger, jeweils über **Try it out** → **Execute**:

1. `GET /api/auth/csrf`
2. `POST /api/auth/login` mit `{ "username": "<Admin-Name>", "password": "<Passwort>" }` → `204`
3. Nur beim allerersten Login: `POST /api/auth/change-password` mit `{ "currentPassword": "…", "newPassword": "…" }`, danach erneut Schritt 1 und 2 mit dem neuen Passwort.

## 5. Testfälle

### T1: Ohne Kontaktadresse wartet die Mail

```bash
sfsql "UPDATE ApplicationSettings SET ContactEmail = NULL;"
neue_anfrage
```

Etwa 5 Sekunden warten, dann `mailstatus` ausführen oder in Swagger `GET /api/admin/contact-request-emails`.

**Erwartung:** Die neue Mail steht auf `Failed` mit `Keine Kontaktadresse eingestellt.`. Im API-Log steht eine Warnung `… no contact e-mail address is set …`. Mailpit bleibt leer.

### T2: Kontaktadresse setzen, die wartende Mail geht raus

Swagger: `PUT /api/admin/settings` mit `{ "contactEmail": "info@schuelerfirma.test" }`.

**Erwartung:** `200` mit `"requeuedEmails": 1` (oder mehr, falls schon ältere wartende Mails da waren). Wenige Sekunden später ist die Mail in Mailpit, und `mailstatus` zeigt `Sent`. Im API-Log steht `User … changed the contact e-mail address from (none) to info@schuelerfirma.test` und `Mail of contact request … sent`.

### T3: Inhalt der Mail prüfen

Mail in Mailpit anklicken.

| Wo in Mailpit | Erwartung |
| --- | --- |
| Kopf der Mail | Von „Webseite Schülerfirma“ `<webseite@schuelerfirma.test>`, an `info@schuelerfirma.test`, Betreff „Kontaktanfrage: Frage zum Kiosk“ |
| Reiter **Text** | Name, E-Mail, Zeitpunkt (deutsche Zeit), Betreff, die Nachricht über zwei Zeilen, Umlaute richtig („geöffnet“, „Grüße“, „Lüneburg“) |
| Reiter **HTML** | Gibt es nicht bzw. ist leer: Die Mail ist reiner Text |
| Reiter **Headers** | `Reply-To: erika@example.test`; die Adresse des Besuchers steht nie bei `From` |

Variante B: Dass die Mail überhaupt angekommen ist, beweist schon Verschlüsselung und Anmeldung, denn dieses Mailpit nimmt ohne beides nichts an. Neuere Mailpit-Versionen vermerken das zusätzlich im obersten `Received`-Eintrag im Reiter **Headers**.

### T4: Eine neue Anfrage geht direkt raus

```bash
neue_anfrage "Zweite Anfrage"
```

**Erwartung:** Die Mail ist praktisch sofort in Mailpit, `mailstatus` zeigt `Sent`: Der Endpunkt weckt den Versand direkt, ohne auf das nächste Nachsehen zu warten.

### T5: Ungültige Kontaktadresse wird abgelehnt

Swagger: `PUT /api/admin/settings` nacheinander mit `{ "contactEmail": "info@" }` und `{ "contactEmail": "Info <info@schuelerfirma.test>" }`.

**Erwartung:** Beide Male `400`. `GET /api/admin/settings` zeigt weiter `info@schuelerfirma.test`.

### T6: Mailserver kurz weg, die Mail kommt trotzdem an

```bash
podman stop mailpit
neue_anfrage "Während Ausfall"
```

Etwa 5 Sekunden warten, dann `mailstatus` ausführen.

**Erwartung:** Die Mail steht auf `Pending` mit `versuche` = 1, einem Zeitpunkt für den nächsten Versuch und einem Verbindungsfehler in `LastError`. Im API-Log steht eine Warnung `… not sent (attempt 1) …`. Die API läuft normal weiter. Ein Besucher hätte trotzdem `202` bekommen.

```bash
podman start mailpit
```

**Erwartung:** Beim nächsten Versuch (nach 10 bzw. 40 Sekunden) kommt die Mail in Mailpit an, `mailstatus` zeigt `Sent`. Hat es länger als etwa 50 Sekunden gedauert, steht sie auf `Failed`, dann weiter mit T7. Ohne auf den nächsten Versuch zu warten: in Swagger `POST /api/admin/contact-requests/{id}/email` oder `POST /api/admin/contact-request-emails/retry-failed`, dann geht die wartende Mail sofort raus.

### T7: Fehlgeschlagene Mails neu starten

```bash
podman stop mailpit
neue_anfrage "Endgültig fehlgeschlagen"
```

Etwa eine Minute warten, dann `mailstatus` ausführen. **Erwartung:** `Failed` nach 3 Versuchen; im API-Log steht ein Fehler `… failed after 3 attempt(s); it waits for an admin`.

```bash
podman start mailpit
```

Swagger: `POST /api/admin/contact-request-emails/retry-failed`.

**Erwartung:** `200` mit `"requeued": 1` (oder mehr), die Mail ist kurz danach in Mailpit.

### T8: Eine Mail erneut senden

Eine ID aus `mailstatus` nehmen, deren Mail auf `Sent` steht. Swagger: `POST /api/admin/contact-requests/{id}/email` mit dieser ID.

**Erwartung:** `202`, und die Mail ist ein zweites Mal in Mailpit. Mit einer ID, die es nicht gibt (z. B. `99999`), kommt `404`.

### T9 (nur Variante B): Falsches Passwort

```bash
cd backend/src/Schuelerfirma.Api && dotnet user-secrets set "Smtp:Password" "falsch" && cd -
```

API neu starten (Strg+C, `dotnet run`), in Swagger neu anmelden (Schritt 4), dann im zweiten Terminal:

```bash
neue_anfrage "Falsches Passwort"
```

**Erwartung:** Nach etwa 5 Sekunden zeigt `mailstatus` einen Anmeldefehler (`AuthenticationException`) in `LastError`, nach 3 Versuchen `Failed`. In Mailpit kommt nichts an.

Danach das richtige Passwort wieder setzen und die API neu starten:

```bash
cd backend/src/Schuelerfirma.Api && dotnet user-secrets set "Smtp:Password" "mailpit-test" && cd -
```

### T10 (nur Variante B): Nicht vertrauenswürdiges Zertifikat wird abgelehnt

```bash
sudo rm /etc/pki/ca-trust/source/anchors/mailpit-test.pem && sudo update-ca-trust
```

API neu starten, in Swagger neu anmelden, dann:

```bash
neue_anfrage "Fremdes Zertifikat"
```

**Erwartung:** `LastError` zeigt eine `SslHandshakeException`, in Mailpit kommt nichts an. Genau das schützt auf dem Server davor, dass sich jemand als Mailserver ausgibt und Passwort und Anfragen mitliest.

Danach das Zertifikat wieder eintragen und die API neu starten:

```bash
sudo cp "$HOME/mailpit-test/cert.pem" /etc/pki/ca-trust/source/anchors/mailpit-test.pem && sudo update-ca-trust
```

### T11: Daten eines Besuchers löschen

Swagger: `POST /api/admin/personal-data/erase` mit `{ "email": "erika@example.test" }`.

**Erwartung:** `200` mit der Zahl der gelöschten Anfragen; `mailstatus` zeigt keine Zeilen dieser Anfragen mehr. Die Mails in Mailpit bleiben: Was einmal verschickt ist, liegt im Postfach und muss dort gelöscht werden.

### T12: Das Kontaktformular prüft die Eingaben

Swagger: `POST /api/public/contact-requests` nacheinander mit

1. `{ "firstName": "", "lastName": "Muster\nmann", "email": "erika@", "subject": "Frage", "message": "Hallo" }`
2. `{ "firstName": "Bot", "lastName": "Bot", "email": "bot@example.test", "subject": "Spam", "message": "Spam", "website": "https://spam.example" }`

**Erwartung:** Beim ersten `400` mit deutschen Meldungen an `FirstName`, `LastName` und `Email`. Beim zweiten `202` wie bei einem Menschen, aber `mailstatus` zeigt keine neue Zeile und in Mailpit kommt nichts an (Honeypot). Im API-Log steht `Discarded a contact request with filled honeypot field`, ohne Inhalte.

### T13: Anfragen im Verwaltungsbereich

```bash
neue_anfrage "Für die Verwaltung"
```

Swagger:

1. `GET /api/admin/contact-requests` → `200` mit `items` (neueste zuerst, ohne Nachricht), `page`, `pageSize`, `totalCount`.
2. `GET /api/admin/contact-requests/{id}` mit der ID der neuesten Anfrage → mit `message`.
3. `PUT /api/admin/contact-requests/{id}/status` mit `{ "status": "InProgress" }` → `204`; danach zeigt `GET /api/admin/contact-requests?status=InProgress` genau diese Anfrage. Mit `{ "status": "Archiviert" }` kommt `400`.
4. `DELETE /api/admin/contact-requests/{id}` → `204`; die Anfrage ist weg, und `mailstatus` zeigt ihre Zeile nicht mehr. Ein zweites `DELETE` gibt `404`.

Im API-Log steht zu jedem Schritt `User … contact request …` mit der ID, ohne Namen oder Text.

## 6. Aufräumen

```bash
podman rm -f mailpit
cd backend/src/Schuelerfirma.Api
for key in Smtp:Host Smtp:Port Smtp:Security Smtp:From Smtp:Username Smtp:Password \
           Email:Outbox:PollInterval Email:Outbox:RetryDelay Email:Outbox:MaxAttempts RateLimiting:Contact:PermitLimit; do
  dotnet user-secrets remove "$key"
done
cd -
# Nur nach Variante B:
sudo rm -f /etc/pki/ca-trust/source/anchors/mailpit-test.pem && sudo update-ca-trust
rm -rf "$HOME/mailpit-test"
```

Ohne `Smtp:Host` schreibt die API in Development die Mails wieder nur ins Log.

## Fehlersuche

| Problem | Ursache und Lösung |
| --- | --- |
| `mailstatus` zeigt nichts oder meldet einen Fehler | MySQL läuft nicht oder der Container heißt anders: `podman ps`, Name in `sfsql` anpassen. |
| Mail bleibt lange `Pending` | Die API läuft nicht oder wurde nach dem Setzen von `Email:Outbox:*` nicht neu gestartet. |
| Swagger antwortet `400` „Sicherheitstoken fehlt oder ist ungültig“ | `GET /api/auth/csrf` erneut ausführen. |
| Swagger antwortet `401` | Nach einem Neustart der API neu anmelden (Schritt 4). |
| Variante B: `SslHandshakeException`, obwohl das Zertifikat eingetragen ist | `sudo update-ca-trust` vergessen oder API nicht neu gestartet. |
| Variante A: Mails scheitern, obwohl Mailpit läuft | Mailpit läuft noch in Variante B (verlangt STARTTLS und Anmeldung); Mailpit mit dem Befehl aus Variante A neu starten. |
| `neue_anfrage` zeigt `HTTP 000` | Die API läuft nicht (Schritt 4) oder unter einem anderen Port; dann `api=` in `neue_anfrage` anpassen. |
| `neue_anfrage` zeigt `HTTP 429` | Zu viele Anfragen: `RateLimiting:Contact:PermitLimit` aus Schritt 3 setzen und die API neu starten. |
| `neue_anfrage` zeigt `HTTP 400` | Hilfsbefehle aus Schritt 1 erneut einfügen; ein eigener Betreff darf keine Anführungszeichen enthalten. |
