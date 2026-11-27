//
//  AppDelegate.swift
//  Port2FAClient
//
//  Created by Admin on 20.10.21.
//

import Cocoa

extension Notification.Name {
    static let port2faOpenURL = Notification.Name("Port2FA.OpenURL")
    static let port2faKnockNow = Notification.Name("Port2FA.KnockNow")
    static let port2faStatusUpdated = Notification.Name("Port2FA.StatusUpdated")
    static let port2faLanguageChanged = Notification.Name("Port2FA.LanguageChanged")
}

@main
class AppDelegate: NSObject, NSApplicationDelegate {

    private var statusItem: NSStatusItem?
    private var miOpen: NSMenuItem?
    private var miKnock: NSMenuItem?
    private var miQuit: NSMenuItem?
    private var pendingURLs: [URL] = []
    private var mainViewReady = false

    func applicationDidFinishLaunching(_ aNotification: Notification) {
        setupStatusBar()
        NotificationCenter.default.addObserver(self, selector: #selector(onStatusUpdated(_:)), name: .port2faStatusUpdated, object: nil)
        NotificationCenter.default.addObserver(self, selector: #selector(onLanguageChanged(_:)), name: .port2faLanguageChanged, object: nil)
    }

    func applicationWillTerminate(_ aNotification: Notification) {
        NotificationCenter.default.removeObserver(self)
    }

    func applicationSupportsSecureRestorableState(_ app: NSApplication) -> Bool {
        return true
    }

    // Handle p2fa2:// links and double-clicked .p2fa files
    func application(_ application: NSApplication, open urls: [URL]) {
        if mainViewReady {
            for url in urls {
                NotificationCenter.default.post(name: .port2faOpenURL, object: url)
            }
            showMainWindow()
        } else {
            pendingURLs.append(contentsOf: urls)
        }
    }

    func markMainViewReady() {
        mainViewReady = true
        if !pendingURLs.isEmpty {
            let queued = pendingURLs
            pendingURLs.removeAll()
            DispatchQueue.main.async {
                for url in queued {
                    NotificationCenter.default.post(name: .port2faOpenURL, object: url)
                }
            }
        }
    }

    // MARK: - Menu Bar Status Item (Tray)

    private func setupStatusBar() {
        let item = NSStatusBar.system.statusItem(withLength: NSStatusItem.variableLength)
        statusItem = item
        setStatusColor(.systemGray)

        let menu = NSMenu()
        let openItem = NSMenuItem(title: "Open Port2FA Client", action: #selector(menuOpenClicked(_:)), keyEquivalent: "")
        openItem.target = self
        menu.addItem(openItem)
        miOpen = openItem

        let knockItem = NSMenuItem(title: "Knock Now", action: #selector(menuKnockClicked(_:)), keyEquivalent: "")
        knockItem.target = self
        menu.addItem(knockItem)
        miKnock = knockItem

        menu.addItem(NSMenuItem.separator())

        let quitItem = NSMenuItem(title: "Quit", action: #selector(menuQuitClicked(_:)), keyEquivalent: "q")
        quitItem.target = self
        menu.addItem(quitItem)
        miQuit = quitItem

        item.menu = menu
        updateMenuLabels(openTitle: nil, knockTitle: nil, quitTitle: nil)
    }

    private func setStatusColor(_ color: NSColor) {
        guard let button = statusItem?.button else { return }
        let size = NSSize(width: 14, height: 14)
        let img = NSImage(size: size, flipped: false) { rect in
            let inset = rect.insetBy(dx: 2, dy: 2)
            let path = NSBezierPath(ovalIn: inset)
            color.setFill()
            path.fill()
            NSColor.black.withAlphaComponent(0.25).setStroke()
            path.lineWidth = 1
            path.stroke()
            return true
        }
        img.isTemplate = false
        button.image = img
        button.toolTip = "Port2FA Client"
    }

    @objc private func onStatusUpdated(_ note: Notification) {
        let state = note.userInfo?["state"] as? String ?? "idle"
        switch state {
        case "ok":
            setStatusColor(.systemGreen)
        case "error":
            setStatusColor(.systemRed)
        default:
            setStatusColor(.systemGray)
        }
    }

    @objc private func onLanguageChanged(_ note: Notification) {
        let openTitle = note.userInfo?["open"] as? String
        let knockTitle = note.userInfo?["knock"] as? String
        let quitTitle = note.userInfo?["quit"] as? String
        updateMenuLabels(openTitle: openTitle, knockTitle: knockTitle, quitTitle: quitTitle)
    }

    private func updateMenuLabels(openTitle: String?, knockTitle: String?, quitTitle: String?) {
        if let t = openTitle { miOpen?.title = t }
        if let t = knockTitle { miKnock?.title = t }
        if let t = quitTitle { miQuit?.title = t }
    }

    private func showMainWindow() {
        NSApp.activate(ignoringOtherApps: true)
        for window in NSApp.windows {
            window.makeKeyAndOrderFront(nil)
        }
    }

    @objc private func menuOpenClicked(_ sender: Any?) {
        showMainWindow()
    }

    @objc private func menuKnockClicked(_ sender: Any?) {
        NotificationCenter.default.post(name: .port2faKnockNow, object: nil)
    }

    @objc private func menuQuitClicked(_ sender: Any?) {
        NSApp.terminate(nil)
    }

    // MARK: - Core Data stack

    lazy var persistentContainer: NSPersistentContainer = {
        let container = NSPersistentContainer(name: "Port2FAClient")
        container.loadPersistentStores(completionHandler: { (storeDescription, error) in
            if let error = error {
                fatalError("Unresolved error \(error)")
            }
        })
        return container
    }()

    // MARK: - Core Data Saving and Undo support

    @IBAction func saveAction(_ sender: AnyObject?) {
        let context = persistentContainer.viewContext

        if !context.commitEditing() {
            NSLog("\(NSStringFromClass(type(of: self))) unable to commit editing before saving")
        }
        if context.hasChanges {
            do {
                try context.save()
            } catch {
                let nserror = error as NSError
                NSApplication.shared.presentError(nserror)
            }
        }
    }

    func windowWillReturnUndoManager(window: NSWindow) -> UndoManager? {
        return persistentContainer.viewContext.undoManager
    }

    func applicationShouldTerminate(_ sender: NSApplication) -> NSApplication.TerminateReply {
        let context = persistentContainer.viewContext

        if !context.commitEditing() {
            NSLog("\(NSStringFromClass(type(of: self))) unable to commit editing to terminate")
            return .terminateCancel
        }

        if !context.hasChanges {
            return .terminateNow
        }

        do {
            try context.save()
        } catch {
            let nserror = error as NSError
            let result = sender.presentError(nserror)
            if result {
                return .terminateCancel
            }

            let question = NSLocalizedString("Could not save changes while quitting. Quit anyway?", comment: "Quit without saves error question message")
            let info = NSLocalizedString("Quitting now will lose any changes you have made since the last successful save", comment: "Quit without saves error question info")
            let quitButton = NSLocalizedString("Quit anyway", comment: "Quit anyway button title")
            let cancelButton = NSLocalizedString("Cancel", comment: "Cancel button title")
            let alert = NSAlert()
            alert.messageText = question
            alert.informativeText = info
            alert.addButton(withTitle: quitButton)
            alert.addButton(withTitle: cancelButton)

            let answer = alert.runModal()
            if answer == .alertSecondButtonReturn {
                return .terminateCancel
            }
        }
        return .terminateNow
    }
}
