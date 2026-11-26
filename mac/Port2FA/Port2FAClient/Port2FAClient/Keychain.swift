//
//  Keychain.swift
//  Port2FAClient
//
//  Schluesselbund-Hilfen fuer das 32-Byte-Geheimnis eines Leases.
//  kSecClassGenericPassword, Service "Port2FAClient", Account "<host>:<port>/<leaseId>".
//

import Foundation
import Security

enum Keychain {

    static let service = "Port2FAClient"

    /// Kanonischer Account-Name, z. B. "example.com:3390/7".
    static func account(host: String, port: UInt16, leaseId: UInt32) -> String {
        return "\(host.lowercased()):\(port)/\(leaseId)"
    }

    private static func baseQuery(account: String) -> [String: Any] {
        return [
            kSecClass as String: kSecClassGenericPassword,
            kSecAttrService as String: service,
            kSecAttrAccount as String: account
        ]
    }

    /// Speichert (oder ersetzt) das Geheimnis. true bei Erfolg.
    static func save(secret: Data, account: String) -> Bool {
        let query = baseQuery(account: account)
        let update: [String: Any] = [kSecValueData as String: secret]
        var status = SecItemUpdate(query as CFDictionary, update as CFDictionary)
        if status == errSecItemNotFound {
            var addQuery = query
            addQuery[kSecValueData as String] = secret
            status = SecItemAdd(addQuery as CFDictionary, nil)
        }
        if status != errSecSuccess {
            NSLog("Keychain.save fehlgeschlagen, OSStatus \(status)")
        }
        return status == errSecSuccess
    }

    /// Liest das Geheimnis, nil wenn nicht vorhanden oder nicht lesbar.
    static func load(account: String) -> Data? {
        var query = baseQuery(account: account)
        query[kSecReturnData as String] = true
        query[kSecMatchLimit as String] = kSecMatchLimitOne
        var result: CFTypeRef?
        let status = SecItemCopyMatching(query as CFDictionary, &result)
        guard status == errSecSuccess, let data = result as? Data else {
            return nil
        }
        return data
    }

    /// Loescht das Geheimnis. true, wenn es danach nicht mehr existiert.
    static func delete(account: String) -> Bool {
        let status = SecItemDelete(baseQuery(account: account) as CFDictionary)
        return status == errSecSuccess || status == errSecItemNotFound
    }
}
