export interface ConflictDisplay
{
    message?: string;
    items: ConflictDisplayItem[];
}

export interface ConflictDisplayItem {
    item: string;
    fields: ConflictDisplayField[];
    changes: ConflictDisplayChange[];
}

export interface ConflictDisplayField {
    label: string;
    local: string;
    server: string;
}

export interface ConflictDisplayChange {
    label: string;
    local: string[];
    server: string[];
}