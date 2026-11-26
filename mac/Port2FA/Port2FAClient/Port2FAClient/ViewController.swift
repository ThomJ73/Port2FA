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

    // Platzhalter statt Geheimnis (Spalte "Passwort" in der Tabelle)
    private let secretPlaceholderText = "gespeichert in Schluesselbund"
    private let noSecretText = "kein Geheimnis - Link importieren"

    private let knockClient = KnockClient()
    private var isKnocking = false          // nie zwei Laeufe parallel
    private var rerunRequested = false      // waehrend eines Laufs angefordert -> danach nochmal
    private var monitoringStarted = false
    private var pathMonitor: NWPathMonitor?
    private var ignoreFirstPathUpdate = true
    private var debounceItem: DispatchWorkItem?
    private var periodicTimer: Timer?
    private var importButton: NSButton?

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
        // Nach dem Aufwachen aus dem Ruhezustand neu klopfen (IP kann sich geaendert haben)
        NSWorkspace.shared.notificationCenter.addObserver(self, selector: #selector(systemDidWake(_:)), name: NSWorkspace.didWakeNotification, object: nil)

        addImportButton()

        #if DEBUG
        let selfTestOK = Port2FA.selfTest()
        NSLog("Port2FA selfTest: \(selfTestOK ? "OK" : "FEHLER")")
        #endif
    }

    override func viewDidAppear() {
        super.viewDidAppear()
        startAutoKnock()
        knockAll()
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
            return
        }
        isKnocking = true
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
        if rerunRequested {
            rerunRequested = false
            knockAll()
        }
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
            setStatus(lease, "Ungueltige Lease-Id")
            done()
            return
        }
        guard !host.isEmpty, let port = UInt16(portText), port > 0 else {
            setStatus(lease, "Ungueltiger Server oder Port")
            done()
            return
        }

        let account = Keychain.account(host: host, port: port, leaseId: leaseId)
        guard let secret = Keychain.load(account: account), secret.count == Port2FA.secretLength else {
            // Auch ein altes Klartext-Passwort aus Protokoll v1 aus der Datenbank entfernen
            if stringValue(lease, "lease_passwort") != noSecretText {
                lease.setValue(noSecretText, forKey: "lease_passwort")
            }
            setStatus(lease, "Kein Geheimnis im Schluesselbund (Link importieren)")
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
            setStatus(lease, "Keine Antwort (Server nicht erreichbar oder Zugang ungueltig)")
            return
        }
        switch r.status {
        case Port2FA.statusOK:
            setStatus(lease, "Freigeschaltet")
        case Port2FA.statusNew:
            // Neues Geheimnis SOFORT im Schluesselbund speichern, erst danach die Anzeige aktualisieren
            if let newSecret = r.newSecret, newSecret.count == Port2FA.secretLength, Keychain.save(secret: newSecret, account: account) {
                setStatus(lease, "Freigeschaltet (neue IP)")
            } else {
                setStatus(lease, "Neues Geheimnis konnte nicht im Schluesselbund gespeichert werden")
            }
        case Port2FA.statusClock:
            setStatus(lease, "Uhrzeit dieses Macs stimmt nicht")
        case Port2FA.statusDisabled:
            setStatus(lease, "Zugang deaktiviert")
        default:
            setStatus(lease, "Unbekannte Antwort des Servers")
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


    // MARK: - Link importieren

    private func addImportButton() {
        // Fensterinhalt 736 x 350 (Cocoa-Koordinaten, Ursprung unten links). Frei ist der Streifen
        // oberhalb der Tabellen-Beschriftung rechts von "Leases aktualisieren" (x 20-150) und
        // oberhalb der Buttons "Neuer Lease"/"Lease loeschen"/"Speichern" (y 263-286).
        let button = NSButton(title: "Link importieren...", target: self, action: #selector(importLinkClicked(_:)))
        button.bezelStyle = .rounded
        button.frame = NSRect(x: 280, y: 300, width: 200, height: 24)
        button.autoresizingMask = [.maxXMargin, .minYMargin]
        view.addSubview(button)
        importButton = button
    }

    @objc private func importLinkClicked(_ sender: Any?) {
        if isKnocking {
            showMessage(title: "Bitte kurz warten", text: "Gerade laeuft eine Anfrage an die Server. Bitte versuchen Sie es in einigen Sekunden erneut.", style: .informational)
            return
        }

        let alert = NSAlert()
        alert.messageText = "Port2FA-Link importieren"
        alert.informativeText = "Fuegen Sie den Bereitstellungs-Link (p2fa2://...) ein. Der Link enthaelt das Geheimnis im Klartext; es wird im Schluesselbund abgelegt."
        alert.addButton(withTitle: "Importieren")
        alert.addButton(withTitle: "Abbrechen")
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
            showMessage(title: "Ungueltiger Link", text: "Der Link ist kein gueltiger p2fa2://-Link (Host, Lease-Id und 32-Byte-Schluessel werden benoetigt).", style: .critical)
            return
        }
        guard let ctx = context else {
            return
        }

        // 1. Geheimnis zuerst im Schluesselbund ablegen; scheitert das, bleibt Core Data unveraendert
        let account = Keychain.account(host: link.host, port: link.port, leaseId: link.id)
        guard Keychain.save(secret: link.secret, account: account) else {
            showMessage(title: "Schluesselbund-Fehler", text: "Das Geheimnis konnte nicht im Schluesselbund gespeichert werden. Der Lease wurde nicht angelegt.", style: .critical)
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
        target.setValue("Importiert (\(stamp))", forKey: "lease_leasedate")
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
