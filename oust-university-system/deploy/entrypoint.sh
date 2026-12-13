#!/bin/sh
# لو الفوليوم فاضي، ننسخ ملف البيانات المتهيّأ اللي جوه الصورة عليه.
# بعد كده كل التعديلات بتتحفظ في /data وبتفضل موجودة بعد أي restart.
set -e
SEED="/app/Data/OUST-University-System-DataStore.xlsx"
TARGET="${Excel__Path:-/data/OUST-University-System-DataStore.xlsx}"

if [ ! -f "$TARGET" ] && [ -f "$SEED" ]; then
  echo "workbook: creating $TARGET from the baked-in seed"
  mkdir -p "$(dirname "$TARGET")"
  cp "$SEED" "$TARGET"
fi

exec dotnet Oust.Api.dll
