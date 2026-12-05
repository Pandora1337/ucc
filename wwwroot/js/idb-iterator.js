let cachedDb = null;

/**
 * Retrieves a cached database connection or opens a new one.
 */
function getDB(dbName) {
    if (cachedDb) {
        return Promise.resolve(cachedDb);
    }

    return new Promise((resolve, reject) => {
        const request = indexedDB.open(dbName);
        request.onerror = () => reject(request.error);
        request.onsuccess = () => {
            cachedDb = request.result;
            cachedDb.onclose = () => {
                cachedDb = null;
            };

            resolve(cachedDb);
        };
    });
}

/**
 * Closes DB connection, if open
 */
export function closeDb() {
    if (cachedDb) {
        cachedDb.close();
        cachedDb = null;
    }
}

/**
 * Returns a sequential batch of records from IndexedDB
 */
export async function getRecordBatch(dbName, storeName, lastKeyValue, batchSize) {
    try {
        const db = await getDB(dbName);
        return await new Promise((resolve, reject) => {
            if (!db.objectStoreNames.contains(storeName)) {
                reject(new Error(`Object store '${storeName}' not found.`));
                return;
            }

            const tx = db.transaction(storeName, "readonly");
            const store = tx.objectStore(storeName);
            const results = [];

            let range = null;
            if (lastKeyValue !== null && lastKeyValue !== undefined) {
                // true = exclusive (greater than)
                range = IDBKeyRange.lowerBound(lastKeyValue, true);
            }

            const cursorReq = store.openCursor(range);
            cursorReq.onerror = () => reject(cursorReq.error);
            cursorReq.onsuccess = (e) => {
                const cursor = e.target.result;
                if (!cursor) {
                    resolve({ items: results, done: true, lastKey: null });
                    return;
                }

                results.push(cursor.value);
                if (results.length < batchSize) {
                    cursor.continue();
                } else {
                    resolve({ items: results, done: false, lastKey: cursor.primaryKey });
                }
            };
        });
    } catch {
        closeDb();
    }
}