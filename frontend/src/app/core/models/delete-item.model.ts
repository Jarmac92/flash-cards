export class DeleteItem
{
    constructor(id: string, version: number)
    {
        this.id = id;
        this.version = version;
    }

    id: string;
    version: number;
}