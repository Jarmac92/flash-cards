import { CardBlock, FlashCard } from "../models";

export interface DisplayCard
{
    card: FlashCard;
    blocks: CardBlock[];
    decksAssigned: string[];
}