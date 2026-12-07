export interface ImageBlob {
  id: string;
  mimeType: string;
  data: Blob;
  createdAt: Date;
  updatedAt: Date;
  deletedAt: Date | null;
}

export interface ImageBlobDto {
  id: string;
  mimeType: string;
  data: Blob;
  createdAt: string;
  updatedAt: string;
  deletedAt: string | null;
}

export const ImageBlobMapper = {
  fromDto(dto: ImageBlobDto): ImageBlob {
    return {
      ...dto,
      createdAt: new Date(dto.createdAt),
      updatedAt: new Date(dto.updatedAt),
      deletedAt: dto.deletedAt ? new Date(dto.deletedAt) : null,
    };
  },

  toDto(model: ImageBlob): ImageBlobDto {
    return {
      ...model,
      createdAt: model.createdAt.toISOString(),
      updatedAt: model.updatedAt.toISOString(),
      deletedAt: model.deletedAt?.toISOString() ?? null,
    };
  },
};
