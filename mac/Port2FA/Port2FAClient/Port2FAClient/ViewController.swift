import Cocoa
import CoreData
import Network
import Foundation

// Port2FA-Client fuer macOS, Protokoll v2 (UDP-Klopfen mit HMAC-SHA256).
// Spezifikation: docs/PROTOCOL.md. Das Geheimnis eines Leases liegt NUR im Schluesselbund.
//
// Bedeutung der Core-Data-Attribute der Entity "Leases":
//   lease_id        = Lease-Id (Dezimalzahl als String)
//   lease_name      = Anzeigename
//   lease_server    = Host
//   lease_port      = UDP-Port
//   lease_leasedate = Statustext mit Zeitstempel
//   lease_passwort  = nur Platzhalter, NIE das echte Geheimnis

class ViewController: NSViewController {

    @objc dynamic var context: NSManagedObjectContext! //context fuer cocoa bindings im Viewcontrollergeschmaeus

    // Sprache (Standard: Englisch, umschaltbar ueber Sprachauswahl-Menue)
    private static let languageDefaultsKey = "Port2FA.Language"
    private static let supportedLanguages: [(code: String, label: String)] = [
        ("en", "🇬🇧 English"),
        ("de", "🇩🇪 Deutsch"),
        ("fr", "🇫🇷 Français"),
        ("es", "🇪🇸 Español"),
        ("it", "🇮🇹 Italiano")
    ]

    private static let translations: [String: [String: String]] = [
        "fr": [
            "stored in Keychain": "enregistré dans le trousseau",
            "no secret - import link": "aucun secret - importer le lien",
            "Invalid lease ID": "ID de bail invalide",
            "Invalid server or port": "Serveur ou port invalide",
            "No secret in Keychain (import link)": "Aucun secret dans le trousseau (importer le lien)",
            "No response (server unreachable or access invalid)": "Aucune réponse (serveur inaccessible ou accès invalide)",
            "Authorized": "Autorisé",
            "Authorized (new IP)": "Autorisé (nouvelle IP)",
            "Could not save new secret in Keychain": "Impossible d'enregistrer le nouveau secret dans le trousseau",
            "Mac clock is out of sync": "L'horloge de ce Mac n'est pas synchronisée",
            "Access disabled": "Accès désactivé",
            "Unknown server response": "Réponse inconnue du serveur",
            "Import Link…": "Importer le lien…",
            "Import .p2fa…": "Importer .p2fa…",
            "Knock Now": "Frapper maintenant",
            "New Access": "Nouvel accès",
            "Delete": "Supprimer",
            "Save": "Enregistrer",
            "Open Port2FA Client": "Ouvrir Port2FA Client",
            "Quit": "Quitter",
            "Key": "Clé",
            "Status": "Statut",
            "Active Leases – (Leases grant access to services provided by the server)": "Accès actifs – (Les baux autorisent l'accès aux services du serveur)",
            "Could not read file": "Impossible de lire le fichier",
            "The selected .p2fa file is empty or could not be read.": "Le fichier .p2fa sélectionné est vide ou illisible.",
            "Please wait": "Veuillez patienter",
            "A request to the servers is currently in progress. Please try again in a few seconds.": "Une requête vers les serveurs est actuellement en cours. Veuillez réessayer dans quelques secondes.",
            "Import Port2FA Link": "Importer un lien Port2FA",
            "Paste the provisioning link (p2fa2://...). The link contains the secret in plain text; it will be stored in the Keychain.": "Collez le lien de configuration (p2fa2://...). Le lien contient le secret en clair ; il sera enregistré dans le trousseau.",
            "Import": "Importer",
            "Cancel": "Annuler",
            "Invalid Link": "Lien invalide",
            "The link is not a valid p2fa2:// link (host, lease ID, and 32-byte key are required).": "Le lien n'est pas un lien p2fa2:// valide (hôte, ID de bail et clé de 32 octets requis).",
            "Keychain Error": "Erreur du trousseau",
            "The secret could not be saved in the Keychain. The lease was not created.": "Le secret n'a pas pu être enregistré dans le trousseau. Le bail n'a pas été créé.",
            "Imported": "Importé"
        ],
        "es": [
            "stored in Keychain": "guardado en el Llavero",
            "no secret - import link": "sin secreto - importar enlace",
            "Invalid lease ID": "ID de concesión no válido",
            "Invalid server or port": "Servidor o puerto no válido",
            "No secret in Keychain (import link)": "No hay secreto en el Llavero (importar enlace)",
            "No response (server unreachable or access invalid)": "Sin respuesta (servidor inaccesible o acceso no válido)",
            "Authorized": "Autorizado",
            "Authorized (new IP)": "Autorizado (nueva IP)",
            "Could not save new secret in Keychain": "No se pudo guardar el nuevo secreto en el Llavero",
            "Mac clock is out of sync": "El reloj de este Mac no está sincronizado",
            "Access disabled": "Acceso desactivado",
            "Unknown server response": "Respuesta desconocida del servidor",
            "Import Link…": "Importar enlace…",
            "Import .p2fa…": "Importar .p2fa…",
            "Knock Now": "Llamar ahora",
            "New Access": "Nuevo acceso",
            "Delete": "Eliminar",
            "Save": "Guardar",
            "Open Port2FA Client": "Abrir Port2FA Client",
            "Quit": "Salir",
            "Key": "Clave",
            "Status": "Estado",
            "Active Leases – (Leases grant access to services provided by the server)": "Accesos activos – (Las concesiones permiten el acceso a los servicios del servidor)",
            "Could not read file": "No se pudo leer el archivo",
            "The selected .p2fa file is empty or could not be read.": "El archivo .p2fa seleccionado está vacío o no se pudo leer.",
            "Please wait": "Espere un momento",
            "A request to the servers is currently in progress. Please try again in a few seconds.": "Hay una solicitud en curso a los servidores. Inténtelo de nuevo en unos segundos.",
            "Import Port2FA Link": "Importar enlace Port2FA",
            "Paste the provisioning link (p2fa2://...). The link contains the secret in plain text; it will be stored in the Keychain.": "Pegue el enlace de aprovisionamiento (p2fa2://...). El enlace contiene el secreto en texto plano; se guardará en el Llavero.",
            "Import": "Importar",
            "Cancel": "Cancelar",
            "Invalid Link": "Enlace no válido",
            "The link is not a valid p2fa2:// link (host, lease ID, and 32-byte key are required).": "El enlace no es un enlace p2fa2:// válido (se requieren host, ID de concesión y clave de 32 bytes).",
            "Keychain Error": "Error del Llavero",
            "The secret could not be saved in the Keychain. The lease was not created.": "No se pudo guardar el secreto en el Llavero. No se creó la concesión.",
            "Imported": "Importado"
        ],
        "it": [
            "stored in Keychain": "salvato nel Portachiavi",
            "no secret - import link": "nessun segreto - importa link",
            "Invalid lease ID": "ID lease non valido",
            "Invalid server or port": "Server o porta non validi",
            "No secret in Keychain (import link)": "Nessun segreto nel Portachiavi (importa link)",
            "No response (server unreachable or access invalid)": "Nessuna risposta (server irraggiungibile o accesso non valido)",
            "Authorized": "Autorizzato",
            "Authorized (new IP)": "Autorizzato (nuovo IP)",
            "Could not save new secret in Keychain": "Impossibile salvare il nuovo segreto nel Portachiavi",
            "Mac clock is out of sync": "L'orologio di questo Mac non è sincronizzato",
            "Access disabled": "Accesso disattivato",
            "Unknown server response": "Risposta sconosciuta dal server",
            "Import Link…": "Importa link…",
            "Import .p2fa…": "Importa .p2fa…",
            "Knock Now": "Bussa ora",
            "New Access": "Nuovo accesso",
            "Delete": "Elimina",
            "Save": "Salva",
            "Open Port2FA Client": "Apri Port2FA Client",
            "Quit": "Esci",
            "Key": "Chiave",
            "Status": "Stato",
            "Active Leases – (Leases grant access to services provided by the server)": "Accessi attivi – (I lease consentono l'accesso ai servizi del server)",
            "Could not read file": "Impossibile leggere il file",
            "The selected .p2fa file is empty or could not be read.": "Il file .p2fa selezionato è vuoto o non può essere letto.",
            "Please wait": "Attendere prego",
            "A request to the servers is currently in progress. Please try again in a few seconds.": "È attualmente in corso una richiesta ai server. Riprova tra qualche secondo.",
            "Import Port2FA Link": "Importa link Port2FA",
            "Paste the provisioning link (p2fa2://...). The link contains the secret in plain text; it will be stored in the Keychain.": "Incolla il link di configurazione (p2fa2://...). Il link contiene il segreto in chiaro; verrà salvato nel Portachiavi.",
            "Import": "Importa",
            "Cancel": "Annulla",
            "Invalid Link": "Link non valido",
            "The link is not a valid p2fa2:// link (host, lease ID, and 32-byte key are required).": "Il link non è un link p2fa2:// valido (sono richiesti host, ID lease e chiave a 32 byte).",
            "Keychain Error": "Errore del Portachiavi",
            "The secret could not be saved in the Keychain. The lease was not created.": "Impossibile salvare il segreto nel Portachiavi. Il lease non è stato creato.",
            "Imported": "Importato"
        ]
    ]

    private var currentLanguage: String {
        get {
            let code = UserDefaults.standard.string(forKey: ViewController.languageDefaultsKey) ?? "en"
            return ViewController.supportedLanguages.contains(where: { $0.code == code }) ? code : "en"
        }
        set {
            let valid = ViewController.supportedLanguages.contains(where: { $0.code == newValue }) ? newValue : "en"
            UserDefaults.standard.set(valid, forKey: ViewController.languageDefaultsKey)
        }
    }

    private func t(_ en: String, _ de: String) -> String {
        switch currentLanguage {
        case "de":
            return de
        case "fr", "es", "it":
            return ViewController.translations[currentLanguage]?[en] ?? en
        default:
            return en
        }
    }

    // Platzhalter statt Geheimnis (Spalte "Passwort" in der Tabelle)
    private var secretPlaceholderText: String {
        return t("stored in Keychain", "gespeichert in Schlüsselbund")
    }
    private var noSecretText: String {
        return t("no secret - import link", "kein Geheimnis - Link importieren")
    }

    private let knockClient = KnockClient()
    private var isKnocking = false          // nie zwei Laeufe parallel
    private var rerunRequested = false      // waehrend eines Laufs angefordert -> danach nochmal
    private var runHadFailure = false       // fuer Status-Farbe im Menueleisten-Icon
    private var monitoringStarted = false
    private var pathMonitor: NWPathMonitor?
    private var ignoreFirstPathUpdate = true
    private var debounceItem: DispatchWorkItem?
    private var periodicTimer: Timer?
    private var btnImport: NSButton?
    private var btnImportFile: NSButton?
    private var popLanguage: NSPopUpButton?
    private var btnKnockNow: NSButton?
    private var btnNewLease: NSButton?
    private var btnDeleteLease: NSButton?
    private var btnSave: NSButton?
    private var lblHeader: NSTextField?

    private let statusDateFormatter: DateFormatter = {
        let f = DateFormatter()
        f.dateFormat = "dd.MM.yyyy HH:mm:ss"
        return f
    }()


    // MARK: - Lebenszyklus

    override func viewDidLoad() {
        super.viewDidLoad()
        guard let myAppDelegate = NSApplication.shared.delegate as? AppDelegate else {
            return
        }
        context = myAppDelegate.persistentContainer.viewContext

        // Beim Speichern geloeschter Leases auch den Schluesselbund-Eintrag loeschen
        NotificationCenter.default.addObserver(self, selector: #selector(contextWillSave(_:)), name: .NSManagedObjectContextWillSave, object: context)
        // Externe Links (p2fa2://) und .p2fa-Dateien sowie Menueleisten-Befehle empfangen
        NotificationCenter.default.addObserver(self, selector: #selector(onOpenURLNotification(_:)), name: .port2faOpenURL, object: nil)
        NotificationCenter.default.addObserver(self, selector: #selector(onKnockNowNotification(_:)), name: .port2faKnockNow, object: nil)
        // Nach dem Aufwachen aus dem Ruhezustand neu klopfen (IP kann sich geaendert haben)
        NSWorkspace.shared.notificationCenter.addObserver(self, selector: #selector(systemDidWake(_:)), name: NSWorkspace.didWakeNotification, object: nil)

        locateStoryboardControls()
        addImportButton()

        #if DEBUG
        let selfTestOK = Port2FA.selfTest()
        NSLog("Port2FA selfTest: \(selfTestOK ? "OK" : "FEHLER")")
        #endif
    }

    override func viewDidAppear() {
        super.viewDidAppear()
        view.window?.title = "Port2FA Client"
        startAutoKnock()
        knockAll()
        if let appDelegate = NSApplication.shared.delegate as? AppDelegate {
            appDelegate.markMainViewReady()
        }
    }

    deinit {
        periodicTimer?.invalidate()
        pathMonitor?.cancel()
        debounceItem?.cancel()
        NotificationCenter.default.removeObserver(self)
        NSWorkspace.shared.notificationCenter.removeObserver(self)
    }

    override var representedObject: Any? {
        didSet {
        // Update the view, if already loaded.
        }
    }


    // MARK: - Aktionen aus dem Storyboard (Namen nicht aendern!)

    @IBAction func cmdLeasesAktualisieren(_ sender: NSButton) {
        knockAll()
    }


    @IBAction func speichern(_ sender: NSButton) {
        do{try context.save()}
        catch{print(error)}
    }


    // MARK: - Auto-Klopfen

    private func startAutoKnock() {
        if monitoringStarted {
            return
        }
        monitoringStarted = true

        let monitor = NWPathMonitor()
        monitor.pathUpdateHandler = { [weak self] path in
            let available = (path.status == .satisfied)
            DispatchQueue.main.async {
                self?.pathChanged(available: available)
            }
        }
        monitor.start(queue: DispatchQueue(label: "Port2FA.pathmonitor"))
        pathMonitor = monitor

        // Zusaetzlich alle 10 Minuten (z. B. wenn der Provider die IP wechselt, ohne dass das lokale Netz es merkt)
        periodicTimer = Timer.scheduledTimer(withTimeInterval: 600.0, repeats: true) { [weak self] _ in
            self?.knockAll()
        }
    }

    private func pathChanged(available: Bool) {
        // Der erste Aufruf meldet nur den Ausgangszustand (der Start klopft ohnehin)
        if ignoreFirstPathUpdate {
            ignoreFirstPathUpdate = false
            return
        }
        if available {
            scheduleDebouncedKnock()
        }
    }

    @objc private func systemDidWake(_ notification: Notification) {
        scheduleDebouncedKnock()
    }

    /// Klopft 3 s nach der letzten Netzwerkaenderung (Entprellung).
    private func scheduleDebouncedKnock() {
        debounceItem?.cancel()
        let item = DispatchWorkItem { [weak self] in
            self?.knockAll()
        }
        debounceItem = item
        DispatchQueue.main.asyncAfter(deadline: .now() + 3.0, execute: item)
    }


    // MARK: - Klopfen (alle Leases nacheinander, Hauptthread)

    func knockAll() {
        if isKnocking {
            rerunRequested = true
            return
        }
        guard let ctx = context else {
            return
        }
        let request = NSFetchRequest<NSManagedObject>(entityName: "Leases")
        let leases: [NSManagedObject]
        do {
            leases = try ctx.fetch(request)
        } catch {
            NSLog("Leases konnten nicht gelesen werden: \(error)")
            return
        }
        if leases.isEmpty {
            postTrayStatus("idle")
            return
        }
        isKnocking = true
        runHadFailure = false
        knockNext(leases, index: 0)
    }

    private func knockNext(_ leases: [NSManagedObject], index: Int) {
        if index >= leases.count {
            finishRun()
            return
        }
        knockLease(leases[index]) { [weak self] in
            self?.knockNext(leases, index: index + 1)
        }
    }

    private func finishRun() {
        isKnocking = false
        saveIfNeeded()
        postTrayStatus(runHadFailure ? "error" : "ok")
        if rerunRequested {
            rerunRequested = false
            knockAll()
        }
    }

    private func postTrayStatus(_ state: String) {
        NotificationCenter.default.post(name: .port2faStatusUpdated, object: nil, userInfo: ["state": state])
    }

    private func knockLease(_ lease: NSManagedObject, done: @escaping () -> Void) {
        if lease.isDeleted || lease.managedObjectContext == nil {
            done()
            return
        }
        let idText = stringValue(lease, "lease_id")
        let host = stringValue(lease, "lease_server")
        let portText = stringValue(lease, "lease_port")

        guard let leaseId = UInt32(idText) else {
            runHadFailure = true
            setStatus(lease, t("Invalid lease ID", "Ungültige Lease-ID"))
            done()
            return
        }
        guard !host.isEmpty, let port = UInt16(portText), port > 0 else {
            runHadFailure = true
            setStatus(lease, t("Invalid server or port", "Ungültiger Server oder Port"))
            done()
            return
        }

        let account = Keychain.account(host: host, port: port, leaseId: leaseId)
        guard let secret = Keychain.load(account: account), secret.count == Port2FA.secretLength else {
            runHadFailure = true
            // Auch ein altes Klartext-Passwort aus Protokoll v1 aus der Datenbank entfernen
            if stringValue(lease, "lease_passwort") != noSecretText {
                lease.setValue(noSecretText, forKey: "lease_passwort")
            }
            setStatus(lease, t("No secret in Keychain (import link)", "Kein Geheimnis im Schlüsselbund (Link importieren)"))
            done()
            return
        }
        if stringValue(lease, "lease_passwort") != secretPlaceholderText {
            lease.setValue(secretPlaceholderText, forKey: "lease_passwort")
        }

        knockClient.knock(host: host, port: port, leaseId: leaseId, secret: secret) { [weak self] response in
            guard let self = self else {
                return
            }
            self.handleResponse(response, lease: lease, account: account)
            done()
        }
    }

    private func handleResponse(_ response: Port2FA.Response?, lease: NSManagedObject, account: String) {
        if lease.isDeleted || lease.managedObjectContext == nil {
            return
        }
        guard let r = response else {
            runHadFailure = true
            setStatus(lease, t("No response (server unreachable or access invalid)", "Keine Antwort (Server nicht erreichbar oder Zugang ungültig)"))
            return
        }
        switch r.status {
        case Port2FA.statusOK:
            setStatus(lease, t("Authorized", "Freigeschaltet"))
        case Port2FA.statusNew:
            // Neues Geheimnis SOFORT im Schluesselbund speichern, erst danach die Anzeige aktualisieren
            if let newSecret = r.newSecret, newSecret.count == Port2FA.secretLength, Keychain.save(secret: newSecret, account: account) {
                setStatus(lease, t("Authorized (new IP)", "Freigeschaltet (neue IP)"))
            } else {
                runHadFailure = true
                setStatus(lease, t("Could not save new secret in Keychain", "Neues Geheimnis konnte nicht im Schlüsselbund gespeichert werden"))
            }
        case Port2FA.statusClock:
            runHadFailure = true
            setStatus(lease, t("Mac clock is out of sync", "Uhrzeit dieses Macs stimmt nicht"))
        case Port2FA.statusDisabled:
            runHadFailure = true
            setStatus(lease, t("Access disabled", "Zugang deaktiviert"))
        default:
            runHadFailure = true
            setStatus(lease, t("Unknown server response", "Unbekannte Antwort des Servers"))
        }
    }


    // MARK: - Core-Data-Hilfen (nur Hauptthread)

    private func stringValue(_ object: NSManagedObject, _ key: String) -> String {
        let value = object.value(forKey: key) as? String ?? ""
        return value.trimmingCharacters(in: .whitespacesAndNewlines)
    }

    private func setStatus(_ lease: NSManagedObject, _ text: String) {
        let stamp = statusDateFormatter.string(from: Date())
        lease.setValue("\(text) (\(stamp))", forKey: "lease_leasedate")
        saveIfNeeded()
    }

    private func saveIfNeeded() {
        guard let ctx = context, ctx.hasChanges else {
            return
        }
        do {
            try ctx.save()
        } catch {
            NSLog("Core Data speichern fehlgeschlagen: \(error)")
        }
    }

    /// Schluesselbund-Account eines Lease-Objekts (nil bei ungueltigen Feldern).
    private func keychainAccount(for lease: NSManagedObject) -> String? {
        guard let leaseId = UInt32(stringValue(lease, "lease_id")),
              let port = UInt16(stringValue(lease, "lease_port")) else {
            return nil
        }
        let host = stringValue(lease, "lease_server")
        if host.isEmpty {
            return nil
        }
        return Keychain.account(host: host, port: port, leaseId: leaseId)
    }

    /// Wird vor jedem Speichern aufgerufen: Schluesselbund-Eintraege geloeschter Leases entfernen.
    /// (Der Button "Lease loeschen" ruft im Storyboard remove: des Array-Controllers auf, nicht den ViewController.)
    @objc private func contextWillSave(_ notification: Notification) {
        guard let ctx = notification.object as? NSManagedObjectContext else {
            return
        }
        for object in ctx.deletedObjects {
            if object.entity.name != "Leases" {
                continue
            }
            if let account = keychainAccount(for: object) {
                _ = Keychain.delete(account: account)
            }
        }
    }


    // MARK: - Storyboard-Elemente finden & lokalisiert aktualisieren

    private func locateStoryboardControls() {
        for sub in view.subviews {
            if let btn = sub as? NSButton {
                let actionName = btn.action.map { NSStringFromSelector($0) } ?? ""
                switch actionName {
                case "cmdLeasesAktualisieren:":
                    btnKnockNow = btn
                case "add:":
                    btnNewLease = btn
                case "remove:":
                    btnDeleteLease = btn
                case "speichern:":
                    btnSave = btn
                default:
                    break
                }
            } else if let tf = sub as? NSTextField, !tf.isEditable {
                lblHeader = tf
            }
        }
    }

    @objc private func onKnockNowNotification(_ note: Notification) {
        knockAll()
    }

    @objc private func onOpenURLNotification(_ note: Notification) {
        guard let url = note.object as? URL else { return }
        if url.scheme?.lowercased() == "p2fa2" {
            importLink(url.absoluteString, clearPasteboardIfEqual: "")
        } else if url.isFileURL {
            importP2faFile(url)
        }
    }

    // MARK: - Link & .p2fa-Datei importieren

    private func addImportButton() {
        // Fensterinhalt 736 x 350 (Cocoa-Koordinaten, Ursprung unten links).
        let importBtn = NSButton(title: "", target: self, action: #selector(importLinkClicked(_:)))
        importBtn.bezelStyle = .rounded
        importBtn.frame = NSRect(x: 280, y: 300, width: 138, height: 24)
        importBtn.autoresizingMask = [.maxXMargin, .minYMargin]
        view.addSubview(importBtn)
        btnImport = importBtn

        let fileBtn = NSButton(title: "", target: self, action: #selector(importFileClicked(_:)))
        fileBtn.bezelStyle = .rounded
        fileBtn.frame = NSRect(x: 428, y: 300, width: 128, height: 24)
        fileBtn.autoresizingMask = [.maxXMargin, .minYMargin]
        view.addSubview(fileBtn)
        btnImportFile = fileBtn

        let langPop = NSPopUpButton(frame: NSRect(x: 566, y: 300, width: 150, height: 24), pullsDown: false)
        langPop.autoresizingMask = [.maxXMargin, .minYMargin]
        for lang in ViewController.supportedLanguages {
            langPop.addItem(withTitle: lang.label)
        }
        langPop.target = self
        langPop.action = #selector(languageChanged(_:))
        view.addSubview(langPop)
        popLanguage = langPop

        updateLanguageUI()
    }

    private func updateLanguageUI() {
        btnImport?.title = t("Import Link…", "Link importieren…")
        btnImportFile?.title = t("Import .p2fa…", ".p2fa importieren…")
        btnKnockNow?.title = t("Knock Now", "Jetzt anklopfen")
        btnNewLease?.title = t("New Access", "Neuer Zugang")
        btnDeleteLease?.title = t("Delete", "Löschen")
        btnSave?.title = t("Save", "Speichern")
        lblHeader?.stringValue = t(
            "Active Leases – (Leases grant access to services provided by the server)",
            "Aktive Zugänge – (Zugänge berechtigen zum Zugriff auf die vom Server bereitgestellten Dienste)"
        )

        if let table = findTableView(in: view) {
            let cols = table.tableColumns
            if cols.count >= 6 {
                cols[0].headerCell.stringValue = "ID"
                cols[1].headerCell.stringValue = "Name"
                cols[2].headerCell.stringValue = t("Key", "Schlüssel")
                cols[3].headerCell.stringValue = "Server"
                cols[4].headerCell.stringValue = "Port"
                cols[5].headerCell.stringValue = t("Status", "Status")
                table.headerView?.needsDisplay = true
            }
        }

        if let index = ViewController.supportedLanguages.firstIndex(where: { $0.code == currentLanguage }) {
            popLanguage?.selectItem(at: index)
        }

        NotificationCenter.default.post(
            name: .port2faLanguageChanged,
            object: nil,
            userInfo: [
                "open": t("Open Port2FA Client", "Port2FA Client öffnen"),
                "knock": t("Knock Now", "Jetzt anklopfen"),
                "quit": t("Quit", "Beenden")
            ]
        )
    }

    @objc private func importFileClicked(_ sender: Any?) {
        if isKnocking {
            showMessage(
                title: t("Please wait", "Bitte kurz warten"),
                text: t("A request to the servers is currently in progress. Please try again in a few seconds.", "Gerade läuft eine Anfrage an die Server. Bitte versuchen Sie es in einigen Sekunden erneut."),
                style: .informational
            )
            return
        }
        let panel = NSOpenPanel()
        panel.canChooseFiles = true
        panel.canChooseDirectories = false
        panel.allowsMultipleSelection = false
        panel.allowedFileTypes = ["p2fa"]
        guard panel.runModal() == .OK, let url = panel.url else {
            return
        }
        importP2faFile(url)
    }

    private func importP2faFile(_ url: URL) {
        guard let content = try? String(contentsOf: url, encoding: .utf8) else {
            showMessage(
                title: t("Could not read file", "Datei nicht lesbar"),
                text: t("The selected .p2fa file is empty or could not be read.", "Die gewählte .p2fa-Datei ist leer oder konnte nicht gelesen werden."),
                style: .critical
            )
            return
        }
        let firstLine = content
            .components(separatedBy: .newlines)
            .map { $0.trimmingCharacters(in: .whitespacesAndNewlines) }
            .first(where: { !$0.isEmpty }) ?? ""
        if firstLine.isEmpty {
            showMessage(
                title: t("Could not read file", "Datei nicht lesbar"),
                text: t("The selected .p2fa file is empty or could not be read.", "Die gewählte .p2fa-Datei ist leer oder konnte nicht gelesen werden."),
                style: .critical
            )
            return
        }
        importLink(firstLine, clearPasteboardIfEqual: "")
    }

    @objc private func languageChanged(_ sender: NSPopUpButton) {
        let index = sender.indexOfSelectedItem
        if index >= 0 && index < ViewController.supportedLanguages.count {
            currentLanguage = ViewController.supportedLanguages[index].code
            updateLanguageUI()
        }
    }

    @objc private func importLinkClicked(_ sender: Any?) {
        if isKnocking {
            showMessage(
                title: t("Please wait", "Bitte kurz warten"),
                text: t("A request to the servers is currently in progress. Please try again in a few seconds.", "Gerade läuft eine Anfrage an die Server. Bitte versuchen Sie es in einigen Sekunden erneut."),
                style: .informational
            )
            return
        }

        let alert = NSAlert()
        alert.messageText = t("Import Port2FA Link", "Port2FA-Link importieren")
        alert.informativeText = t(
            "Paste the provisioning link (p2fa2://...). The link contains the secret in plain text; it will be stored in the Keychain.",
            "Fügen Sie den Bereitstellungs-Link (p2fa2://...) ein. Der Link enthält das Geheimnis im Klartext; es wird im Schlüsselbund abgelegt."
        )
        alert.addButton(withTitle: t("Import", "Importieren"))
        alert.addButton(withTitle: t("Cancel", "Abbrechen"))
        alert.alertStyle = .informational

        let field = NSTextField(frame: NSRect(x: 0, y: 0, width: 440, height: 24))
        field.placeholderString = "p2fa2://host:3390/1?name=...&key=..."
        let pasteboardText = NSPasteboard.general.string(forType: .string)?.trimmingCharacters(in: .whitespacesAndNewlines) ?? ""
        if pasteboardText.lowercased().hasPrefix("p2fa2://") {
            field.stringValue = pasteboardText
        }
        alert.accessoryView = field
        alert.window.initialFirstResponder = field

        guard alert.runModal() == .alertFirstButtonReturn else {
            return
        }
        let input = field.stringValue.trimmingCharacters(in: .whitespacesAndNewlines)
        importLink(input, clearPasteboardIfEqual: pasteboardText)
    }

    private func importLink(_ input: String, clearPasteboardIfEqual pasteboardText: String) {
        guard let link = Port2FA.parseLink(input) else {
            showMessage(
                title: t("Invalid Link", "Ungültiger Link"),
                text: t("The link is not a valid p2fa2:// link (host, lease ID, and 32-byte key are required).", "Der Link ist kein gültiger p2fa2://-Link (Host, Lease-ID und 32-Byte-Schlüssel werden benötigt)."),
                style: .critical
            )
            return
        }
        guard let ctx = context else {
            return
        }

        // 1. Geheimnis zuerst im Schluesselbund ablegen; scheitert das, bleibt Core Data unveraendert
        let account = Keychain.account(host: link.host, port: link.port, leaseId: link.id)
        guard Keychain.save(secret: link.secret, account: account) else {
            showMessage(
                title: t("Keychain Error", "Schlüsselbund-Fehler"),
                text: t("The secret could not be saved in the Keychain. The lease was not created.", "Das Geheimnis konnte nicht im Schlüsselbund gespeichert werden. Der Lease wurde nicht angelegt."),
                style: .critical
            )
            return
        }

        // 2. Vorhandenen Lease (gleicher Host/Port/Id) suchen oder neu anlegen
        var existing: NSManagedObject? = nil
        let request = NSFetchRequest<NSManagedObject>(entityName: "Leases")
        let all = (try? ctx.fetch(request)) ?? []
        for object in all {
            if object.isDeleted {
                continue
            }
            if keychainAccount(for: object) == account {
                existing = object
                break
            }
        }
        let target: NSManagedObject
        if let found = existing {
            target = found
        } else {
            target = NSEntityDescription.insertNewObject(forEntityName: "Leases", into: ctx)
        }
        let displayName = link.name.isEmpty ? link.host : link.name
        let stamp = statusDateFormatter.string(from: Date())
        target.setValue(String(link.id), forKey: "lease_id")
        target.setValue(displayName, forKey: "lease_name")
        target.setValue(link.host, forKey: "lease_server")
        target.setValue(String(link.port), forKey: "lease_port")
        target.setValue(secretPlaceholderText, forKey: "lease_passwort")
        target.setValue("\(t("Imported", "Importiert")) (\(stamp))", forKey: "lease_leasedate")
        saveIfNeeded()
        refreshTable()

        // 3. Die Zwischenablage enthaelt das Geheimnis im Klartext -> leeren, falls sie den Link enthielt
        if !pasteboardText.isEmpty && pasteboardText == input {
            NSPasteboard.general.clearContents()
        }

        // 4. Sofort klopfen
        knockAll()
    }

    /// Der Array-Controller im Storyboard hat keinen Outlet im ViewController. Er wird ueber die
    /// Bindung der ersten Tabellenspalte gefunden und neu geladen, damit neu angelegte Leases erscheinen.
    private func refreshTable() {
        guard let table = findTableView(in: view),
              let column = table.tableColumns.first,
              let info = column.infoForBinding(.value) else {
            return
        }
        if let controller = info[NSBindingInfoKey(rawValue: "NSObservedObject")] as? NSArrayController {
            controller.fetch(nil)
        }
    }

    private func findTableView(in root: NSView) -> NSTableView? {
        if let table = root as? NSTableView {
            return table
        }
        for sub in root.subviews {
            if let found = findTableView(in: sub) {
                return found
            }
        }
        return nil
    }

    private func showMessage(title: String, text: String, style: NSAlert.Style) {
        let alert = NSAlert()
        alert.messageText = title
        alert.informativeText = text
        alert.alertStyle = style
        alert.addButton(withTitle: "OK")
        alert.runModal()
    }

}



// MARK: - UDP-Klopfen

/// Ein einzelner Versuch: ein Datagramm senden, bis zu 3 s auf eine gueltige Antwort warten.
/// Alle Zustaende werden auf der eigenen seriellen Queue veraendert, das Ergebnis kommt auf dem Hauptthread.
final class KnockAttempt {

    static let timeoutSeconds: Double = 3.0

    private let queue = DispatchQueue(label: "Port2FA.knock")
    private let connection: NWConnection
    private let packet: Data
    private let nonce: Data
    private let secret: Data
    private var finished = false
    private var completion: ((Port2FA.Response?) -> Void)?

    init?(host: String, port: UInt16, packet: Data, nonce: Data, secret: Data) {
        guard let nwPort = NWEndpoint.Port(rawValue: port), !host.isEmpty, !packet.isEmpty else {
            return nil
        }
        self.connection = NWConnection(host: NWEndpoint.Host(host), port: nwPort, using: .udp)
        self.packet = packet
        self.nonce = nonce
        self.secret = secret
    }

    func start(completion: @escaping (Port2FA.Response?) -> Void) {
        self.completion = completion
        connection.stateUpdateHandler = { [weak self] state in
            guard let self = self else {
                return
            }
            switch state {
            case .ready:
                self.sendRequest()
            case .failed(_):
                self.finish(nil)
            default:
                break
            }
        }
        connection.start(queue: queue)
        queue.asyncAfter(deadline: .now() + KnockAttempt.timeoutSeconds) { [weak self] in
            self?.finish(nil)
        }
    }

    private func sendRequest() {
        connection.send(content: packet, completion: .contentProcessed({ [weak self] error in
            if error != nil {
                self?.finish(nil)
            }
        }))
        receiveNext()
    }

    private func receiveNext() {
        connection.receiveMessage { [weak self] data, _, _, error in
            guard let self = self, !self.finished else {
                return
            }
            if error != nil {
                self.finish(nil)
                return
            }
            // Nur eine Antwort mit gueltigem Tag UND passendem Nonce-Echo wird akzeptiert;
            // alles andere wird verworfen und weiter bis zum Timeout gewartet.
            if let data = data, let response = Port2FA.parseResponse(data, key: self.secret, nonce: self.nonce) {
                self.finish(response)
                return
            }
            self.receiveNext()
        }
    }

    private func finish(_ response: Port2FA.Response?) {
        if finished {
            return
        }
        finished = true
        connection.stateUpdateHandler = nil
        connection.cancel()
        let handler = completion
        completion = nil
        DispatchQueue.main.async {
            handler?(response)
        }
    }
}


/// Klopft an einen Server: 3 Versuche mit je 3 s Timeout, jedes Mal mit neuer Nonce und neuem Zeitstempel.
/// Nur vom Hauptthread aufrufen; der Aufrufer stellt sicher, dass nie zwei Laeufe parallel sind.
final class KnockClient {

    static let maxAttempts = 3

    private var currentAttempt: KnockAttempt?

    func knock(host: String, port: UInt16, leaseId: UInt32, secret: Data, completion: @escaping (Port2FA.Response?) -> Void) {
        run(attemptNo: 1, host: host, port: port, leaseId: leaseId, secret: secret, completion: completion)
    }

    private func run(attemptNo: Int, host: String, port: UInt16, leaseId: UInt32, secret: Data, completion: @escaping (Port2FA.Response?) -> Void) {
        let nonce = Port2FA.randomNonce()
        let timestamp = Int64(Date().timeIntervalSince1970)
        let packet = Port2FA.buildRequest(leaseId: leaseId, secret: secret, timestamp: timestamp, nonce: nonce)
        guard let attempt = KnockAttempt(host: host, port: port, packet: packet, nonce: nonce, secret: secret) else {
            completion(nil)
            return
        }
        currentAttempt = attempt
        attempt.start { response in
            // Hauptthread
            if let r = response {
                self.currentAttempt = nil
                completion(r)
                return
            }
            if attemptNo < KnockClient.maxAttempts {
                self.run(attemptNo: attemptNo + 1, host: host, port: port, leaseId: leaseId, secret: secret, completion: completion)
            } else {
                self.currentAttempt = nil
                completion(nil)
            }
        }
    }
}
