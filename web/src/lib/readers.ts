/** Small boundary readers: every value that crosses from JSON into a typed object is checked here and throws if wrong. */

export type JsonRecord = Record<string, unknown>;

export function isRecord(value: unknown): value is JsonRecord {
  return typeof value === "object" && value !== null && !Array.isArray(value);
}

export function readRecord(value: unknown, what: string): JsonRecord {
  if (!isRecord(value)) throw new Error(`${what} must be an object.`);
  return value;
}

export function readString(record: JsonRecord, key: string): string {
  const value = record[key];
  if (typeof value !== "string") throw new Error(`'${key}' must be a string.`);
  return value;
}

export function readNullableString(record: JsonRecord, key: string): string | null {
  const value = record[key];
  if (value === null || value === undefined) return null;
  if (typeof value !== "string") throw new Error(`'${key}' must be a string or null.`);
  return value;
}

export function readNumber(record: JsonRecord, key: string): number {
  const value = record[key];
  if (typeof value !== "number" || !Number.isFinite(value)) throw new Error(`'${key}' must be a finite number.`);
  return value;
}

export function readNullableNumber(record: JsonRecord, key: string): number | null {
  const value = record[key];
  if (value === null || value === undefined) return null;
  if (typeof value !== "number" || !Number.isFinite(value)) throw new Error(`'${key}' must be a finite number or null.`);
  return value;
}

export function readBoolean(record: JsonRecord, key: string): boolean {
  const value = record[key];
  if (typeof value !== "boolean") throw new Error(`'${key}' must be a boolean.`);
  return value;
}

export function readArray(record: JsonRecord, key: string): unknown[] {
  const value = record[key];
  if (!Array.isArray(value)) throw new Error(`'${key}' must be an array.`);
  return value;
}

export function readStringArray(record: JsonRecord, key: string): string[] {
  return readArray(record, key).map((item) => {
    if (typeof item !== "string") throw new Error(`'${key}' must contain only strings.`);
    return item;
  });
}

export function readNullableNumberMap(record: JsonRecord, key: string): Record<string, number | null> {
  const value = readRecord(record[key], `'${key}'`);
  const result: Record<string, number | null> = {};
  for (const [code, entry] of Object.entries(value)) {
    if (entry !== null && (typeof entry !== "number" || !Number.isFinite(entry))) {
      throw new Error(`'${key}.${code}' must be a finite number or null.`);
    }
    result[code] = entry;
  }
  return result;
}
