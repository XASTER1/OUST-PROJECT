#!/bin/sh
# لو الفوليوم فاضي، ننسخ ملف البيانات المتهيّأ اللي جوه الصورة عليه.
# بعد كده كل التعديلات بتتحفظ في /data وبتفضل موجودة بعد أي restart.
set -e
SEED="/app/Data/OUST-University-System-DataStore.xlsx"
TARGET="${Excel__Path:-/data/OUST-University-System-DataStore.xlsx}"

# Excel__Reset=true: يمسح ملف الفوليوم عشان يتبني من جديد من النسخة اللي جوه الصورة.
# (بيتستخدم بعد أي تغيير في التهيئة؛ سيبه false في التشغيل العادي وإلا الغياب المسجّل بيضيع.)
if [ "${Excel__Reset:-false}" = "true" ] && [ -f "$TARGET" ]; then
  echo "workbook: Excel__Reset=true - removing $TARGET"
  rm -f "$TARGET"
fi

if [ ! -f "$TARGET" ] && [ -f "$SEED" ]; then
  echo "workbook: creating $TARGET from the baked-in seed"
  mkdir -p "$(dirname "$TARGET")"
  cp "$SEED" "$TARGET"
fi

exec dotnet Oust.Api.dll
