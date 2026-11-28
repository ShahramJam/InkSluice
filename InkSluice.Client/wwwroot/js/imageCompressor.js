window.inkSluiceMedia = {
    compressAndUploadToSas: async function (inputElement, fileIndex, sasUrl, maxWidth, quality) {
        const file = inputElement.files[fileIndex];
        if (!file) {
            throw new Error(`File at index ${fileIndex} not found.`);
        }

        const imageBitmap = await createImageBitmap(file);
        let targetWidth = imageBitmap.width;
        let targetHeight = imageBitmap.height;

        if (maxWidth && targetWidth > maxWidth) {
            const ratio = maxWidth / targetWidth;
            targetWidth = Math.round(targetWidth * ratio);
            targetHeight = Math.round(targetHeight * ratio);
        }

        const canvas = document.createElement("canvas");
        canvas.width = targetWidth;
        canvas.height = targetHeight;

        const ctx = canvas.getContext("2d");
        ctx.drawImage(imageBitmap, 0, 0, targetWidth, targetHeight);
        imageBitmap.close();

        const webpBlob = await new Promise((resolve, reject) => {
            canvas.toBlob(
                (blob) => (blob ? resolve(blob) : reject(new Error("WebP conversion failed."))),
                "image/webp",
                quality || 0.85
            );
        });

        const uploadResponse = await fetch(sasUrl, {
            method: "PUT",
            headers: {
                "x-ms-blob-type": "BlockBlob",
                "Content-Type": "image/webp"
            },
            body: webpBlob
        });

        if (!uploadResponse.ok) {
            const errorText = await uploadResponse.text();
            throw new Error(`Blob upload failed (${uploadResponse.status}): ${errorText}`);
        }

        return webpBlob.size;
    }
};
