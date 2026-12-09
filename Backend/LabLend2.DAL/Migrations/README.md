# Migrationen

Code-First: `../Data/LabLendContext.cs` und `../Data/Configurations/` sind die maßgebliche Schemadefinition. `scripts/setup-db.sh` bzw. `scripts/setup-db.ps1` im Repository erzeugen die Initial-Migration inklusive ModelSnapshot per EF-CLI, ergänzen `DatabaseObjects.Up` am Ende von Up und `DatabaseObjects.Down` am Anfang von Down und exportieren `initial.sql`. Die SQL-Ressourcen `Sql/Initial/Cube.sql`, `Views.sql` und `Triggers.sql` werden nach dem Seed in dieser Reihenfolge installiert und in umgekehrter Abhängigkeitsreihenfolge entfernt.

Nach erfolgreichem Setup die generierte Migration, den Snapshot und `initial.sql` committen. Einmal angewendete Migrationen und zugehörige SQL-Ressourcen bleiben unverändert. Neue SQL-Objekte oder Änderungen in einer neuen Migration versionieren. Die frühere manuell abgeleitete Schemavorschau wurde entfernt.

Diese ZIP-Version enthält noch keine tatsächlich generierte Initial-Migration. Sie ist für eine neue Testdatenbank gedacht; eine bereits mit einem früheren ZIP erzeugte Datenbank benötigt eine eigene Upgrade-Migration und darf nicht ungeprüft überschrieben werden.
