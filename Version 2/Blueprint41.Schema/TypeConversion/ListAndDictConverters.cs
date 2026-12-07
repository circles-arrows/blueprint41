using System;
using System.Collections.Generic;
using System.Linq;

using Blueprint41.Core;
using Blueprint41.TypeConversion;

namespace Blueprint41.Core
{
    public abstract partial class Conversion
    {
        private static void RegisterCollectionConversions()
        {
            AddBuiltIn(new ListOfObjectToArrayOfBool());
            AddBuiltIn(new ListOfObjectToListOfBool());
            AddBuiltIn(new ArrayOfBoolToListOfObject());
            AddBuiltIn(new ListOfBoolToListOfObject());
            AddBuiltIn(new ListOfObjectToArrayOfBoolNullable());
            AddBuiltIn(new ListOfObjectToListOfBoolNullable());
            AddBuiltIn(new ArrayOfBoolNullableToListOfObject());
            AddBuiltIn(new ListOfBoolNullableToListOfObject());
            AddBuiltIn(new ListOfObjectToArrayOfSbyte());
            AddBuiltIn(new ListOfObjectToListOfSbyte());
            AddBuiltIn(new ArrayOfSbyteToListOfObject());
            AddBuiltIn(new ListOfSbyteToListOfObject());
            AddBuiltIn(new ListOfObjectToArrayOfSbyteNullable());
            AddBuiltIn(new ListOfObjectToListOfSbyteNullable());
            AddBuiltIn(new ArrayOfSbyteNullableToListOfObject());
            AddBuiltIn(new ListOfSbyteNullableToListOfObject());
            AddBuiltIn(new ListOfObjectToArrayOfShort());
            AddBuiltIn(new ListOfObjectToListOfShort());
            AddBuiltIn(new ArrayOfShortToListOfObject());
            AddBuiltIn(new ListOfShortToListOfObject());
            AddBuiltIn(new ListOfObjectToArrayOfShortNullable());
            AddBuiltIn(new ListOfObjectToListOfShortNullable());
            AddBuiltIn(new ArrayOfShortNullableToListOfObject());
            AddBuiltIn(new ListOfShortNullableToListOfObject());
            AddBuiltIn(new ListOfObjectToArrayOfInt());
            AddBuiltIn(new ListOfObjectToListOfInt());
            AddBuiltIn(new ArrayOfIntToListOfObject());
            AddBuiltIn(new ListOfIntToListOfObject());
            AddBuiltIn(new ListOfObjectToArrayOfIntNullable());
            AddBuiltIn(new ListOfObjectToListOfIntNullable());
            AddBuiltIn(new ArrayOfIntNullableToListOfObject());
            AddBuiltIn(new ListOfIntNullableToListOfObject());
            AddBuiltIn(new ListOfObjectToArrayOfLong());
            AddBuiltIn(new ListOfObjectToListOfLong());
            AddBuiltIn(new ArrayOfLongToListOfObject());
            AddBuiltIn(new ListOfLongToListOfObject());
            AddBuiltIn(new ListOfObjectToArrayOfLongNullable());
            AddBuiltIn(new ListOfObjectToListOfLongNullable());
            AddBuiltIn(new ArrayOfLongNullableToListOfObject());
            AddBuiltIn(new ListOfLongNullableToListOfObject());
            AddBuiltIn(new ListOfObjectToArrayOfFloat());
            AddBuiltIn(new ListOfObjectToListOfFloat());
            AddBuiltIn(new ArrayOfFloatToListOfObject());
            AddBuiltIn(new ListOfFloatToListOfObject());
            AddBuiltIn(new ListOfObjectToArrayOfFloatNullable());
            AddBuiltIn(new ListOfObjectToListOfFloatNullable());
            AddBuiltIn(new ArrayOfFloatNullableToListOfObject());
            AddBuiltIn(new ListOfFloatNullableToListOfObject());
            AddBuiltIn(new ListOfObjectToArrayOfDouble());
            AddBuiltIn(new ListOfObjectToListOfDouble());
            AddBuiltIn(new ArrayOfDoubleToListOfObject());
            AddBuiltIn(new ListOfDoubleToListOfObject());
            AddBuiltIn(new ListOfObjectToArrayOfDoubleNullable());
            AddBuiltIn(new ListOfObjectToListOfDoubleNullable());
            AddBuiltIn(new ArrayOfDoubleNullableToListOfObject());
            AddBuiltIn(new ListOfDoubleNullableToListOfObject());
            AddBuiltIn(new ListOfObjectToArrayOfChar());
            AddBuiltIn(new ListOfObjectToListOfChar());
            AddBuiltIn(new ArrayOfCharToListOfObject());
            AddBuiltIn(new ListOfCharToListOfObject());
            AddBuiltIn(new ListOfObjectToArrayOfCharNullable());
            AddBuiltIn(new ListOfObjectToListOfCharNullable());
            AddBuiltIn(new ArrayOfCharNullableToListOfObject());
            AddBuiltIn(new ListOfCharNullableToListOfObject());
            AddBuiltIn(new ListOfObjectToArrayOfString());
            AddBuiltIn(new ListOfObjectToListOfString());
            AddBuiltIn(new ArrayOfStringToListOfObject());
            AddBuiltIn(new ListOfStringToListOfObject());
            AddBuiltIn(new ListOfObjectToArrayOfDateTime());
            AddBuiltIn(new ListOfObjectToListOfDateTime());
            AddBuiltIn(new ArrayOfDateTimeToListOfObject());
            AddBuiltIn(new ListOfDateTimeToListOfObject());
            AddBuiltIn(new ListOfObjectToArrayOfDateTimeNullable());
            AddBuiltIn(new ListOfObjectToListOfDateTimeNullable());
            AddBuiltIn(new ArrayOfDateTimeNullableToListOfObject());
            AddBuiltIn(new ListOfDateTimeNullableToListOfObject());
            AddBuiltIn(new ListOfObjectToArrayOfGuid());
            AddBuiltIn(new ListOfObjectToListOfGuid());
            AddBuiltIn(new ArrayOfGuidToListOfObject());
            AddBuiltIn(new ListOfGuidToListOfObject());
            AddBuiltIn(new ListOfObjectToArrayOfGuidNullable());
            AddBuiltIn(new ListOfObjectToListOfGuidNullable());
            AddBuiltIn(new ArrayOfGuidNullableToListOfObject());
            AddBuiltIn(new ListOfGuidNullableToListOfObject());
            AddBuiltIn(new ListOfObjectToArrayOfDecimal());
            AddBuiltIn(new ListOfObjectToListOfDecimal());
            AddBuiltIn(new ArrayOfDecimalToListOfObject());
            AddBuiltIn(new ListOfDecimalToListOfObject());
            AddBuiltIn(new ListOfObjectToArrayOfDecimalNullable());
            AddBuiltIn(new ListOfObjectToListOfDecimalNullable());
            AddBuiltIn(new ArrayOfDecimalNullableToListOfObject());
            AddBuiltIn(new ListOfDecimalNullableToListOfObject());
            AddBuiltIn(new ListOfObjectToArrayOfCompressedString());
            AddBuiltIn(new ListOfObjectToListOfCompressedString());
            AddBuiltIn(new ArrayOfCompressedStringToListOfObject());
            AddBuiltIn(new ListOfCompressedStringToListOfObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfBoolBool());
            AddBuiltIn(new DictOfBoolBoolToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfBoolBoolNullable());
            AddBuiltIn(new DictOfBoolBoolNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfBoolSbyte());
            AddBuiltIn(new DictOfBoolSbyteToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfBoolSbyteNullable());
            AddBuiltIn(new DictOfBoolSbyteNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfBoolShort());
            AddBuiltIn(new DictOfBoolShortToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfBoolShortNullable());
            AddBuiltIn(new DictOfBoolShortNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfBoolInt());
            AddBuiltIn(new DictOfBoolIntToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfBoolIntNullable());
            AddBuiltIn(new DictOfBoolIntNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfBoolLong());
            AddBuiltIn(new DictOfBoolLongToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfBoolLongNullable());
            AddBuiltIn(new DictOfBoolLongNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfBoolFloat());
            AddBuiltIn(new DictOfBoolFloatToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfBoolFloatNullable());
            AddBuiltIn(new DictOfBoolFloatNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfBoolDouble());
            AddBuiltIn(new DictOfBoolDoubleToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfBoolDoubleNullable());
            AddBuiltIn(new DictOfBoolDoubleNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfBoolChar());
            AddBuiltIn(new DictOfBoolCharToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfBoolCharNullable());
            AddBuiltIn(new DictOfBoolCharNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfBoolString());
            AddBuiltIn(new DictOfBoolStringToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfBoolDateTime());
            AddBuiltIn(new DictOfBoolDateTimeToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfBoolDateTimeNullable());
            AddBuiltIn(new DictOfBoolDateTimeNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfBoolGuid());
            AddBuiltIn(new DictOfBoolGuidToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfBoolGuidNullable());
            AddBuiltIn(new DictOfBoolGuidNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfBoolDecimal());
            AddBuiltIn(new DictOfBoolDecimalToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfBoolDecimalNullable());
            AddBuiltIn(new DictOfBoolDecimalNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfBoolCompressedString());
            AddBuiltIn(new DictOfBoolCompressedStringToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfSbyteBool());
            AddBuiltIn(new DictOfSbyteBoolToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfSbyteBoolNullable());
            AddBuiltIn(new DictOfSbyteBoolNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfSbyteSbyte());
            AddBuiltIn(new DictOfSbyteSbyteToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfSbyteSbyteNullable());
            AddBuiltIn(new DictOfSbyteSbyteNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfSbyteShort());
            AddBuiltIn(new DictOfSbyteShortToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfSbyteShortNullable());
            AddBuiltIn(new DictOfSbyteShortNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfSbyteInt());
            AddBuiltIn(new DictOfSbyteIntToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfSbyteIntNullable());
            AddBuiltIn(new DictOfSbyteIntNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfSbyteLong());
            AddBuiltIn(new DictOfSbyteLongToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfSbyteLongNullable());
            AddBuiltIn(new DictOfSbyteLongNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfSbyteFloat());
            AddBuiltIn(new DictOfSbyteFloatToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfSbyteFloatNullable());
            AddBuiltIn(new DictOfSbyteFloatNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfSbyteDouble());
            AddBuiltIn(new DictOfSbyteDoubleToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfSbyteDoubleNullable());
            AddBuiltIn(new DictOfSbyteDoubleNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfSbyteChar());
            AddBuiltIn(new DictOfSbyteCharToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfSbyteCharNullable());
            AddBuiltIn(new DictOfSbyteCharNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfSbyteString());
            AddBuiltIn(new DictOfSbyteStringToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfSbyteDateTime());
            AddBuiltIn(new DictOfSbyteDateTimeToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfSbyteDateTimeNullable());
            AddBuiltIn(new DictOfSbyteDateTimeNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfSbyteGuid());
            AddBuiltIn(new DictOfSbyteGuidToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfSbyteGuidNullable());
            AddBuiltIn(new DictOfSbyteGuidNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfSbyteDecimal());
            AddBuiltIn(new DictOfSbyteDecimalToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfSbyteDecimalNullable());
            AddBuiltIn(new DictOfSbyteDecimalNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfSbyteCompressedString());
            AddBuiltIn(new DictOfSbyteCompressedStringToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfShortBool());
            AddBuiltIn(new DictOfShortBoolToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfShortBoolNullable());
            AddBuiltIn(new DictOfShortBoolNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfShortSbyte());
            AddBuiltIn(new DictOfShortSbyteToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfShortSbyteNullable());
            AddBuiltIn(new DictOfShortSbyteNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfShortShort());
            AddBuiltIn(new DictOfShortShortToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfShortShortNullable());
            AddBuiltIn(new DictOfShortShortNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfShortInt());
            AddBuiltIn(new DictOfShortIntToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfShortIntNullable());
            AddBuiltIn(new DictOfShortIntNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfShortLong());
            AddBuiltIn(new DictOfShortLongToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfShortLongNullable());
            AddBuiltIn(new DictOfShortLongNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfShortFloat());
            AddBuiltIn(new DictOfShortFloatToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfShortFloatNullable());
            AddBuiltIn(new DictOfShortFloatNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfShortDouble());
            AddBuiltIn(new DictOfShortDoubleToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfShortDoubleNullable());
            AddBuiltIn(new DictOfShortDoubleNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfShortChar());
            AddBuiltIn(new DictOfShortCharToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfShortCharNullable());
            AddBuiltIn(new DictOfShortCharNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfShortString());
            AddBuiltIn(new DictOfShortStringToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfShortDateTime());
            AddBuiltIn(new DictOfShortDateTimeToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfShortDateTimeNullable());
            AddBuiltIn(new DictOfShortDateTimeNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfShortGuid());
            AddBuiltIn(new DictOfShortGuidToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfShortGuidNullable());
            AddBuiltIn(new DictOfShortGuidNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfShortDecimal());
            AddBuiltIn(new DictOfShortDecimalToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfShortDecimalNullable());
            AddBuiltIn(new DictOfShortDecimalNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfShortCompressedString());
            AddBuiltIn(new DictOfShortCompressedStringToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfIntBool());
            AddBuiltIn(new DictOfIntBoolToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfIntBoolNullable());
            AddBuiltIn(new DictOfIntBoolNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfIntSbyte());
            AddBuiltIn(new DictOfIntSbyteToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfIntSbyteNullable());
            AddBuiltIn(new DictOfIntSbyteNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfIntShort());
            AddBuiltIn(new DictOfIntShortToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfIntShortNullable());
            AddBuiltIn(new DictOfIntShortNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfIntInt());
            AddBuiltIn(new DictOfIntIntToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfIntIntNullable());
            AddBuiltIn(new DictOfIntIntNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfIntLong());
            AddBuiltIn(new DictOfIntLongToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfIntLongNullable());
            AddBuiltIn(new DictOfIntLongNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfIntFloat());
            AddBuiltIn(new DictOfIntFloatToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfIntFloatNullable());
            AddBuiltIn(new DictOfIntFloatNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfIntDouble());
            AddBuiltIn(new DictOfIntDoubleToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfIntDoubleNullable());
            AddBuiltIn(new DictOfIntDoubleNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfIntChar());
            AddBuiltIn(new DictOfIntCharToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfIntCharNullable());
            AddBuiltIn(new DictOfIntCharNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfIntString());
            AddBuiltIn(new DictOfIntStringToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfIntDateTime());
            AddBuiltIn(new DictOfIntDateTimeToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfIntDateTimeNullable());
            AddBuiltIn(new DictOfIntDateTimeNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfIntGuid());
            AddBuiltIn(new DictOfIntGuidToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfIntGuidNullable());
            AddBuiltIn(new DictOfIntGuidNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfIntDecimal());
            AddBuiltIn(new DictOfIntDecimalToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfIntDecimalNullable());
            AddBuiltIn(new DictOfIntDecimalNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfIntCompressedString());
            AddBuiltIn(new DictOfIntCompressedStringToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfLongBool());
            AddBuiltIn(new DictOfLongBoolToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfLongBoolNullable());
            AddBuiltIn(new DictOfLongBoolNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfLongSbyte());
            AddBuiltIn(new DictOfLongSbyteToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfLongSbyteNullable());
            AddBuiltIn(new DictOfLongSbyteNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfLongShort());
            AddBuiltIn(new DictOfLongShortToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfLongShortNullable());
            AddBuiltIn(new DictOfLongShortNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfLongInt());
            AddBuiltIn(new DictOfLongIntToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfLongIntNullable());
            AddBuiltIn(new DictOfLongIntNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfLongLong());
            AddBuiltIn(new DictOfLongLongToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfLongLongNullable());
            AddBuiltIn(new DictOfLongLongNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfLongFloat());
            AddBuiltIn(new DictOfLongFloatToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfLongFloatNullable());
            AddBuiltIn(new DictOfLongFloatNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfLongDouble());
            AddBuiltIn(new DictOfLongDoubleToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfLongDoubleNullable());
            AddBuiltIn(new DictOfLongDoubleNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfLongChar());
            AddBuiltIn(new DictOfLongCharToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfLongCharNullable());
            AddBuiltIn(new DictOfLongCharNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfLongString());
            AddBuiltIn(new DictOfLongStringToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfLongDateTime());
            AddBuiltIn(new DictOfLongDateTimeToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfLongDateTimeNullable());
            AddBuiltIn(new DictOfLongDateTimeNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfLongGuid());
            AddBuiltIn(new DictOfLongGuidToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfLongGuidNullable());
            AddBuiltIn(new DictOfLongGuidNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfLongDecimal());
            AddBuiltIn(new DictOfLongDecimalToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfLongDecimalNullable());
            AddBuiltIn(new DictOfLongDecimalNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfLongCompressedString());
            AddBuiltIn(new DictOfLongCompressedStringToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfFloatBool());
            AddBuiltIn(new DictOfFloatBoolToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfFloatBoolNullable());
            AddBuiltIn(new DictOfFloatBoolNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfFloatSbyte());
            AddBuiltIn(new DictOfFloatSbyteToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfFloatSbyteNullable());
            AddBuiltIn(new DictOfFloatSbyteNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfFloatShort());
            AddBuiltIn(new DictOfFloatShortToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfFloatShortNullable());
            AddBuiltIn(new DictOfFloatShortNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfFloatInt());
            AddBuiltIn(new DictOfFloatIntToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfFloatIntNullable());
            AddBuiltIn(new DictOfFloatIntNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfFloatLong());
            AddBuiltIn(new DictOfFloatLongToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfFloatLongNullable());
            AddBuiltIn(new DictOfFloatLongNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfFloatFloat());
            AddBuiltIn(new DictOfFloatFloatToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfFloatFloatNullable());
            AddBuiltIn(new DictOfFloatFloatNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfFloatDouble());
            AddBuiltIn(new DictOfFloatDoubleToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfFloatDoubleNullable());
            AddBuiltIn(new DictOfFloatDoubleNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfFloatChar());
            AddBuiltIn(new DictOfFloatCharToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfFloatCharNullable());
            AddBuiltIn(new DictOfFloatCharNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfFloatString());
            AddBuiltIn(new DictOfFloatStringToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfFloatDateTime());
            AddBuiltIn(new DictOfFloatDateTimeToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfFloatDateTimeNullable());
            AddBuiltIn(new DictOfFloatDateTimeNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfFloatGuid());
            AddBuiltIn(new DictOfFloatGuidToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfFloatGuidNullable());
            AddBuiltIn(new DictOfFloatGuidNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfFloatDecimal());
            AddBuiltIn(new DictOfFloatDecimalToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfFloatDecimalNullable());
            AddBuiltIn(new DictOfFloatDecimalNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfFloatCompressedString());
            AddBuiltIn(new DictOfFloatCompressedStringToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDoubleBool());
            AddBuiltIn(new DictOfDoubleBoolToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDoubleBoolNullable());
            AddBuiltIn(new DictOfDoubleBoolNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDoubleSbyte());
            AddBuiltIn(new DictOfDoubleSbyteToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDoubleSbyteNullable());
            AddBuiltIn(new DictOfDoubleSbyteNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDoubleShort());
            AddBuiltIn(new DictOfDoubleShortToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDoubleShortNullable());
            AddBuiltIn(new DictOfDoubleShortNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDoubleInt());
            AddBuiltIn(new DictOfDoubleIntToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDoubleIntNullable());
            AddBuiltIn(new DictOfDoubleIntNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDoubleLong());
            AddBuiltIn(new DictOfDoubleLongToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDoubleLongNullable());
            AddBuiltIn(new DictOfDoubleLongNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDoubleFloat());
            AddBuiltIn(new DictOfDoubleFloatToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDoubleFloatNullable());
            AddBuiltIn(new DictOfDoubleFloatNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDoubleDouble());
            AddBuiltIn(new DictOfDoubleDoubleToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDoubleDoubleNullable());
            AddBuiltIn(new DictOfDoubleDoubleNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDoubleChar());
            AddBuiltIn(new DictOfDoubleCharToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDoubleCharNullable());
            AddBuiltIn(new DictOfDoubleCharNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDoubleString());
            AddBuiltIn(new DictOfDoubleStringToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDoubleDateTime());
            AddBuiltIn(new DictOfDoubleDateTimeToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDoubleDateTimeNullable());
            AddBuiltIn(new DictOfDoubleDateTimeNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDoubleGuid());
            AddBuiltIn(new DictOfDoubleGuidToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDoubleGuidNullable());
            AddBuiltIn(new DictOfDoubleGuidNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDoubleDecimal());
            AddBuiltIn(new DictOfDoubleDecimalToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDoubleDecimalNullable());
            AddBuiltIn(new DictOfDoubleDecimalNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDoubleCompressedString());
            AddBuiltIn(new DictOfDoubleCompressedStringToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfCharBool());
            AddBuiltIn(new DictOfCharBoolToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfCharBoolNullable());
            AddBuiltIn(new DictOfCharBoolNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfCharSbyte());
            AddBuiltIn(new DictOfCharSbyteToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfCharSbyteNullable());
            AddBuiltIn(new DictOfCharSbyteNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfCharShort());
            AddBuiltIn(new DictOfCharShortToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfCharShortNullable());
            AddBuiltIn(new DictOfCharShortNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfCharInt());
            AddBuiltIn(new DictOfCharIntToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfCharIntNullable());
            AddBuiltIn(new DictOfCharIntNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfCharLong());
            AddBuiltIn(new DictOfCharLongToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfCharLongNullable());
            AddBuiltIn(new DictOfCharLongNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfCharFloat());
            AddBuiltIn(new DictOfCharFloatToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfCharFloatNullable());
            AddBuiltIn(new DictOfCharFloatNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfCharDouble());
            AddBuiltIn(new DictOfCharDoubleToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfCharDoubleNullable());
            AddBuiltIn(new DictOfCharDoubleNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfCharChar());
            AddBuiltIn(new DictOfCharCharToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfCharCharNullable());
            AddBuiltIn(new DictOfCharCharNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfCharString());
            AddBuiltIn(new DictOfCharStringToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfCharDateTime());
            AddBuiltIn(new DictOfCharDateTimeToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfCharDateTimeNullable());
            AddBuiltIn(new DictOfCharDateTimeNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfCharGuid());
            AddBuiltIn(new DictOfCharGuidToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfCharGuidNullable());
            AddBuiltIn(new DictOfCharGuidNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfCharDecimal());
            AddBuiltIn(new DictOfCharDecimalToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfCharDecimalNullable());
            AddBuiltIn(new DictOfCharDecimalNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfCharCompressedString());
            AddBuiltIn(new DictOfCharCompressedStringToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfStringBool());
            AddBuiltIn(new DictOfStringBoolToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfStringBoolNullable());
            AddBuiltIn(new DictOfStringBoolNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfStringSbyte());
            AddBuiltIn(new DictOfStringSbyteToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfStringSbyteNullable());
            AddBuiltIn(new DictOfStringSbyteNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfStringShort());
            AddBuiltIn(new DictOfStringShortToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfStringShortNullable());
            AddBuiltIn(new DictOfStringShortNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfStringInt());
            AddBuiltIn(new DictOfStringIntToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfStringIntNullable());
            AddBuiltIn(new DictOfStringIntNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfStringLong());
            AddBuiltIn(new DictOfStringLongToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfStringLongNullable());
            AddBuiltIn(new DictOfStringLongNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfStringFloat());
            AddBuiltIn(new DictOfStringFloatToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfStringFloatNullable());
            AddBuiltIn(new DictOfStringFloatNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfStringDouble());
            AddBuiltIn(new DictOfStringDoubleToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfStringDoubleNullable());
            AddBuiltIn(new DictOfStringDoubleNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfStringChar());
            AddBuiltIn(new DictOfStringCharToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfStringCharNullable());
            AddBuiltIn(new DictOfStringCharNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfStringString());
            AddBuiltIn(new DictOfStringStringToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfStringDateTime());
            AddBuiltIn(new DictOfStringDateTimeToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfStringDateTimeNullable());
            AddBuiltIn(new DictOfStringDateTimeNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfStringGuid());
            AddBuiltIn(new DictOfStringGuidToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfStringGuidNullable());
            AddBuiltIn(new DictOfStringGuidNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfStringDecimal());
            AddBuiltIn(new DictOfStringDecimalToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfStringDecimalNullable());
            AddBuiltIn(new DictOfStringDecimalNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfStringCompressedString());
            AddBuiltIn(new DictOfStringCompressedStringToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDateTimeBool());
            AddBuiltIn(new DictOfDateTimeBoolToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDateTimeBoolNullable());
            AddBuiltIn(new DictOfDateTimeBoolNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDateTimeSbyte());
            AddBuiltIn(new DictOfDateTimeSbyteToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDateTimeSbyteNullable());
            AddBuiltIn(new DictOfDateTimeSbyteNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDateTimeShort());
            AddBuiltIn(new DictOfDateTimeShortToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDateTimeShortNullable());
            AddBuiltIn(new DictOfDateTimeShortNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDateTimeInt());
            AddBuiltIn(new DictOfDateTimeIntToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDateTimeIntNullable());
            AddBuiltIn(new DictOfDateTimeIntNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDateTimeLong());
            AddBuiltIn(new DictOfDateTimeLongToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDateTimeLongNullable());
            AddBuiltIn(new DictOfDateTimeLongNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDateTimeFloat());
            AddBuiltIn(new DictOfDateTimeFloatToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDateTimeFloatNullable());
            AddBuiltIn(new DictOfDateTimeFloatNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDateTimeDouble());
            AddBuiltIn(new DictOfDateTimeDoubleToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDateTimeDoubleNullable());
            AddBuiltIn(new DictOfDateTimeDoubleNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDateTimeChar());
            AddBuiltIn(new DictOfDateTimeCharToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDateTimeCharNullable());
            AddBuiltIn(new DictOfDateTimeCharNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDateTimeString());
            AddBuiltIn(new DictOfDateTimeStringToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDateTimeDateTime());
            AddBuiltIn(new DictOfDateTimeDateTimeToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDateTimeDateTimeNullable());
            AddBuiltIn(new DictOfDateTimeDateTimeNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDateTimeGuid());
            AddBuiltIn(new DictOfDateTimeGuidToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDateTimeGuidNullable());
            AddBuiltIn(new DictOfDateTimeGuidNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDateTimeDecimal());
            AddBuiltIn(new DictOfDateTimeDecimalToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDateTimeDecimalNullable());
            AddBuiltIn(new DictOfDateTimeDecimalNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDateTimeCompressedString());
            AddBuiltIn(new DictOfDateTimeCompressedStringToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfGuidBool());
            AddBuiltIn(new DictOfGuidBoolToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfGuidBoolNullable());
            AddBuiltIn(new DictOfGuidBoolNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfGuidSbyte());
            AddBuiltIn(new DictOfGuidSbyteToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfGuidSbyteNullable());
            AddBuiltIn(new DictOfGuidSbyteNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfGuidShort());
            AddBuiltIn(new DictOfGuidShortToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfGuidShortNullable());
            AddBuiltIn(new DictOfGuidShortNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfGuidInt());
            AddBuiltIn(new DictOfGuidIntToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfGuidIntNullable());
            AddBuiltIn(new DictOfGuidIntNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfGuidLong());
            AddBuiltIn(new DictOfGuidLongToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfGuidLongNullable());
            AddBuiltIn(new DictOfGuidLongNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfGuidFloat());
            AddBuiltIn(new DictOfGuidFloatToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfGuidFloatNullable());
            AddBuiltIn(new DictOfGuidFloatNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfGuidDouble());
            AddBuiltIn(new DictOfGuidDoubleToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfGuidDoubleNullable());
            AddBuiltIn(new DictOfGuidDoubleNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfGuidChar());
            AddBuiltIn(new DictOfGuidCharToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfGuidCharNullable());
            AddBuiltIn(new DictOfGuidCharNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfGuidString());
            AddBuiltIn(new DictOfGuidStringToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfGuidDateTime());
            AddBuiltIn(new DictOfGuidDateTimeToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfGuidDateTimeNullable());
            AddBuiltIn(new DictOfGuidDateTimeNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfGuidGuid());
            AddBuiltIn(new DictOfGuidGuidToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfGuidGuidNullable());
            AddBuiltIn(new DictOfGuidGuidNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfGuidDecimal());
            AddBuiltIn(new DictOfGuidDecimalToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfGuidDecimalNullable());
            AddBuiltIn(new DictOfGuidDecimalNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfGuidCompressedString());
            AddBuiltIn(new DictOfGuidCompressedStringToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDecimalBool());
            AddBuiltIn(new DictOfDecimalBoolToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDecimalBoolNullable());
            AddBuiltIn(new DictOfDecimalBoolNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDecimalSbyte());
            AddBuiltIn(new DictOfDecimalSbyteToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDecimalSbyteNullable());
            AddBuiltIn(new DictOfDecimalSbyteNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDecimalShort());
            AddBuiltIn(new DictOfDecimalShortToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDecimalShortNullable());
            AddBuiltIn(new DictOfDecimalShortNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDecimalInt());
            AddBuiltIn(new DictOfDecimalIntToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDecimalIntNullable());
            AddBuiltIn(new DictOfDecimalIntNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDecimalLong());
            AddBuiltIn(new DictOfDecimalLongToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDecimalLongNullable());
            AddBuiltIn(new DictOfDecimalLongNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDecimalFloat());
            AddBuiltIn(new DictOfDecimalFloatToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDecimalFloatNullable());
            AddBuiltIn(new DictOfDecimalFloatNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDecimalDouble());
            AddBuiltIn(new DictOfDecimalDoubleToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDecimalDoubleNullable());
            AddBuiltIn(new DictOfDecimalDoubleNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDecimalChar());
            AddBuiltIn(new DictOfDecimalCharToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDecimalCharNullable());
            AddBuiltIn(new DictOfDecimalCharNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDecimalString());
            AddBuiltIn(new DictOfDecimalStringToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDecimalDateTime());
            AddBuiltIn(new DictOfDecimalDateTimeToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDecimalDateTimeNullable());
            AddBuiltIn(new DictOfDecimalDateTimeNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDecimalGuid());
            AddBuiltIn(new DictOfDecimalGuidToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDecimalGuidNullable());
            AddBuiltIn(new DictOfDecimalGuidNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDecimalDecimal());
            AddBuiltIn(new DictOfDecimalDecimalToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDecimalDecimalNullable());
            AddBuiltIn(new DictOfDecimalDecimalNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfDecimalCompressedString());
            AddBuiltIn(new DictOfDecimalCompressedStringToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfCompressedStringBool());
            AddBuiltIn(new DictOfCompressedStringBoolToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfCompressedStringBoolNullable());
            AddBuiltIn(new DictOfCompressedStringBoolNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfCompressedStringSbyte());
            AddBuiltIn(new DictOfCompressedStringSbyteToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfCompressedStringSbyteNullable());
            AddBuiltIn(new DictOfCompressedStringSbyteNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfCompressedStringShort());
            AddBuiltIn(new DictOfCompressedStringShortToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfCompressedStringShortNullable());
            AddBuiltIn(new DictOfCompressedStringShortNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfCompressedStringInt());
            AddBuiltIn(new DictOfCompressedStringIntToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfCompressedStringIntNullable());
            AddBuiltIn(new DictOfCompressedStringIntNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfCompressedStringLong());
            AddBuiltIn(new DictOfCompressedStringLongToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfCompressedStringLongNullable());
            AddBuiltIn(new DictOfCompressedStringLongNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfCompressedStringFloat());
            AddBuiltIn(new DictOfCompressedStringFloatToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfCompressedStringFloatNullable());
            AddBuiltIn(new DictOfCompressedStringFloatNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfCompressedStringDouble());
            AddBuiltIn(new DictOfCompressedStringDoubleToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfCompressedStringDoubleNullable());
            AddBuiltIn(new DictOfCompressedStringDoubleNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfCompressedStringChar());
            AddBuiltIn(new DictOfCompressedStringCharToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfCompressedStringCharNullable());
            AddBuiltIn(new DictOfCompressedStringCharNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfCompressedStringString());
            AddBuiltIn(new DictOfCompressedStringStringToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfCompressedStringDateTime());
            AddBuiltIn(new DictOfCompressedStringDateTimeToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfCompressedStringDateTimeNullable());
            AddBuiltIn(new DictOfCompressedStringDateTimeNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfCompressedStringGuid());
            AddBuiltIn(new DictOfCompressedStringGuidToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfCompressedStringGuidNullable());
            AddBuiltIn(new DictOfCompressedStringGuidNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfCompressedStringDecimal());
            AddBuiltIn(new DictOfCompressedStringDecimalToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfCompressedStringDecimalNullable());
            AddBuiltIn(new DictOfCompressedStringDecimalNullableToDictOfObjectObject());
            AddBuiltIn(new DictOfObjectObjectToDictOfCompressedStringCompressedString());
            AddBuiltIn(new DictOfCompressedStringCompressedStringToDictOfObjectObject());
        }
    }
}

namespace Blueprint41.TypeConversion
{
    #region List<T>

    internal class ListOfObjectToArrayOfBool : Conversion<List<object>?, bool[]?>
    {
        protected override bool[]? Converter(List<object>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => Conversion<bool, bool>.Convert((bool)item)!).ToArray();
        }
    }    
    internal class ListOfObjectToListOfBool : Conversion<List<object>?, List<bool>?>
    {
        protected override List<bool>? Converter(List<object>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => Conversion<bool, bool>.Convert((bool)item)!).ToList();
        }
    }    
    internal class ArrayOfBoolToListOfObject : Conversion<bool[]?, List<object>?>
    {
        protected override List<object>? Converter(bool[]? value)
        {
            if (value is null)
                return null;

            return value.Select(item => (object)Conversion<bool, bool>.Convert(item)!).ToList();
        }
    }    
    internal class ListOfBoolToListOfObject : Conversion<List<bool>?, List<object>?>
    {
        protected override List<object>? Converter(List<bool>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => (object)Conversion<bool, bool>.Convert(item)!).ToList();
        }
    }    
    internal class ListOfObjectToArrayOfBoolNullable : Conversion<List<object?>?, bool?[]?>
    {
        protected override bool?[]? Converter(List<object?>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => Conversion<bool?, bool?>.Convert((bool?)item)!).ToArray();
        }
    }    
    internal class ListOfObjectToListOfBoolNullable : Conversion<List<object?>?, List<bool?>?>
    {
        protected override List<bool?>? Converter(List<object?>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => Conversion<bool?, bool?>.Convert((bool?)item)!).ToList();
        }
    }    
    internal class ArrayOfBoolNullableToListOfObject : Conversion<bool?[]?, List<object?>?>
    {
        protected override List<object?>? Converter(bool?[]? value)
        {
            if (value is null)
                return null;

            return value.Select(item => (object?)Conversion<bool?, bool?>.Convert(item)).ToList();
        }
    }    
    internal class ListOfBoolNullableToListOfObject : Conversion<List<bool?>?, List<object?>?>
    {
        protected override List<object?>? Converter(List<bool?>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => (object?)Conversion<bool?, bool?>.Convert(item)).ToList();
        }
    }    
    internal class ListOfObjectToArrayOfSbyte : Conversion<List<object>?, sbyte[]?>
    {
        protected override sbyte[]? Converter(List<object>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => Conversion<long, sbyte>.Convert((long)item)!).ToArray();
        }
    }    
    internal class ListOfObjectToListOfSbyte : Conversion<List<object>?, List<sbyte>?>
    {
        protected override List<sbyte>? Converter(List<object>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => Conversion<long, sbyte>.Convert((long)item)!).ToList();
        }
    }    
    internal class ArrayOfSbyteToListOfObject : Conversion<sbyte[]?, List<object>?>
    {
        protected override List<object>? Converter(sbyte[]? value)
        {
            if (value is null)
                return null;

            return value.Select(item => (object)Conversion<sbyte, long>.Convert(item)!).ToList();
        }
    }    
    internal class ListOfSbyteToListOfObject : Conversion<List<sbyte>?, List<object>?>
    {
        protected override List<object>? Converter(List<sbyte>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => (object)Conversion<sbyte, long>.Convert(item)!).ToList();
        }
    }    
    internal class ListOfObjectToArrayOfSbyteNullable : Conversion<List<object?>?, sbyte?[]?>
    {
        protected override sbyte?[]? Converter(List<object?>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => Conversion<long?, sbyte?>.Convert((long?)item)!).ToArray();
        }
    }    
    internal class ListOfObjectToListOfSbyteNullable : Conversion<List<object?>?, List<sbyte?>?>
    {
        protected override List<sbyte?>? Converter(List<object?>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => Conversion<long?, sbyte?>.Convert((long?)item)!).ToList();
        }
    }    
    internal class ArrayOfSbyteNullableToListOfObject : Conversion<sbyte?[]?, List<object?>?>
    {
        protected override List<object?>? Converter(sbyte?[]? value)
        {
            if (value is null)
                return null;

            return value.Select(item => (object?)Conversion<sbyte?, long?>.Convert(item)).ToList();
        }
    }    
    internal class ListOfSbyteNullableToListOfObject : Conversion<List<sbyte?>?, List<object?>?>
    {
        protected override List<object?>? Converter(List<sbyte?>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => (object?)Conversion<sbyte?, long?>.Convert(item)).ToList();
        }
    }    
    internal class ListOfObjectToArrayOfShort : Conversion<List<object>?, short[]?>
    {
        protected override short[]? Converter(List<object>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => Conversion<long, short>.Convert((long)item)!).ToArray();
        }
    }    
    internal class ListOfObjectToListOfShort : Conversion<List<object>?, List<short>?>
    {
        protected override List<short>? Converter(List<object>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => Conversion<long, short>.Convert((long)item)!).ToList();
        }
    }    
    internal class ArrayOfShortToListOfObject : Conversion<short[]?, List<object>?>
    {
        protected override List<object>? Converter(short[]? value)
        {
            if (value is null)
                return null;

            return value.Select(item => (object)Conversion<short, long>.Convert(item)!).ToList();
        }
    }    
    internal class ListOfShortToListOfObject : Conversion<List<short>?, List<object>?>
    {
        protected override List<object>? Converter(List<short>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => (object)Conversion<short, long>.Convert(item)!).ToList();
        }
    }    
    internal class ListOfObjectToArrayOfShortNullable : Conversion<List<object?>?, short?[]?>
    {
        protected override short?[]? Converter(List<object?>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => Conversion<long?, short?>.Convert((long?)item)!).ToArray();
        }
    }    
    internal class ListOfObjectToListOfShortNullable : Conversion<List<object?>?, List<short?>?>
    {
        protected override List<short?>? Converter(List<object?>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => Conversion<long?, short?>.Convert((long?)item)!).ToList();
        }
    }    
    internal class ArrayOfShortNullableToListOfObject : Conversion<short?[]?, List<object?>?>
    {
        protected override List<object?>? Converter(short?[]? value)
        {
            if (value is null)
                return null;

            return value.Select(item => (object?)Conversion<short?, long?>.Convert(item)).ToList();
        }
    }    
    internal class ListOfShortNullableToListOfObject : Conversion<List<short?>?, List<object?>?>
    {
        protected override List<object?>? Converter(List<short?>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => (object?)Conversion<short?, long?>.Convert(item)).ToList();
        }
    }    
    internal class ListOfObjectToArrayOfInt : Conversion<List<object>?, int[]?>
    {
        protected override int[]? Converter(List<object>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => Conversion<long, int>.Convert((long)item)!).ToArray();
        }
    }    
    internal class ListOfObjectToListOfInt : Conversion<List<object>?, List<int>?>
    {
        protected override List<int>? Converter(List<object>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => Conversion<long, int>.Convert((long)item)!).ToList();
        }
    }    
    internal class ArrayOfIntToListOfObject : Conversion<int[]?, List<object>?>
    {
        protected override List<object>? Converter(int[]? value)
        {
            if (value is null)
                return null;

            return value.Select(item => (object)Conversion<int, long>.Convert(item)!).ToList();
        }
    }    
    internal class ListOfIntToListOfObject : Conversion<List<int>?, List<object>?>
    {
        protected override List<object>? Converter(List<int>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => (object)Conversion<int, long>.Convert(item)!).ToList();
        }
    }    
    internal class ListOfObjectToArrayOfIntNullable : Conversion<List<object?>?, int?[]?>
    {
        protected override int?[]? Converter(List<object?>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => Conversion<long?, int?>.Convert((long?)item)!).ToArray();
        }
    }    
    internal class ListOfObjectToListOfIntNullable : Conversion<List<object?>?, List<int?>?>
    {
        protected override List<int?>? Converter(List<object?>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => Conversion<long?, int?>.Convert((long?)item)!).ToList();
        }
    }    
    internal class ArrayOfIntNullableToListOfObject : Conversion<int?[]?, List<object?>?>
    {
        protected override List<object?>? Converter(int?[]? value)
        {
            if (value is null)
                return null;

            return value.Select(item => (object?)Conversion<int?, long?>.Convert(item)).ToList();
        }
    }    
    internal class ListOfIntNullableToListOfObject : Conversion<List<int?>?, List<object?>?>
    {
        protected override List<object?>? Converter(List<int?>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => (object?)Conversion<int?, long?>.Convert(item)).ToList();
        }
    }    
    internal class ListOfObjectToArrayOfLong : Conversion<List<object>?, long[]?>
    {
        protected override long[]? Converter(List<object>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => Conversion<long, long>.Convert((long)item)!).ToArray();
        }
    }    
    internal class ListOfObjectToListOfLong : Conversion<List<object>?, List<long>?>
    {
        protected override List<long>? Converter(List<object>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => Conversion<long, long>.Convert((long)item)!).ToList();
        }
    }    
    internal class ArrayOfLongToListOfObject : Conversion<long[]?, List<object>?>
    {
        protected override List<object>? Converter(long[]? value)
        {
            if (value is null)
                return null;

            return value.Select(item => (object)Conversion<long, long>.Convert(item)!).ToList();
        }
    }    
    internal class ListOfLongToListOfObject : Conversion<List<long>?, List<object>?>
    {
        protected override List<object>? Converter(List<long>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => (object)Conversion<long, long>.Convert(item)!).ToList();
        }
    }    
    internal class ListOfObjectToArrayOfLongNullable : Conversion<List<object?>?, long?[]?>
    {
        protected override long?[]? Converter(List<object?>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => Conversion<long?, long?>.Convert((long?)item)!).ToArray();
        }
    }    
    internal class ListOfObjectToListOfLongNullable : Conversion<List<object?>?, List<long?>?>
    {
        protected override List<long?>? Converter(List<object?>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => Conversion<long?, long?>.Convert((long?)item)!).ToList();
        }
    }    
    internal class ArrayOfLongNullableToListOfObject : Conversion<long?[]?, List<object?>?>
    {
        protected override List<object?>? Converter(long?[]? value)
        {
            if (value is null)
                return null;

            return value.Select(item => (object?)Conversion<long?, long?>.Convert(item)).ToList();
        }
    }    
    internal class ListOfLongNullableToListOfObject : Conversion<List<long?>?, List<object?>?>
    {
        protected override List<object?>? Converter(List<long?>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => (object?)Conversion<long?, long?>.Convert(item)).ToList();
        }
    }    
    internal class ListOfObjectToArrayOfFloat : Conversion<List<object>?, float[]?>
    {
        protected override float[]? Converter(List<object>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => Conversion<double, float>.Convert((double)item)!).ToArray();
        }
    }    
    internal class ListOfObjectToListOfFloat : Conversion<List<object>?, List<float>?>
    {
        protected override List<float>? Converter(List<object>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => Conversion<double, float>.Convert((double)item)!).ToList();
        }
    }    
    internal class ArrayOfFloatToListOfObject : Conversion<float[]?, List<object>?>
    {
        protected override List<object>? Converter(float[]? value)
        {
            if (value is null)
                return null;

            return value.Select(item => (object)Conversion<float, double>.Convert(item)!).ToList();
        }
    }    
    internal class ListOfFloatToListOfObject : Conversion<List<float>?, List<object>?>
    {
        protected override List<object>? Converter(List<float>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => (object)Conversion<float, double>.Convert(item)!).ToList();
        }
    }    
    internal class ListOfObjectToArrayOfFloatNullable : Conversion<List<object?>?, float?[]?>
    {
        protected override float?[]? Converter(List<object?>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => Conversion<double?, float?>.Convert((double?)item)!).ToArray();
        }
    }    
    internal class ListOfObjectToListOfFloatNullable : Conversion<List<object?>?, List<float?>?>
    {
        protected override List<float?>? Converter(List<object?>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => Conversion<double?, float?>.Convert((double?)item)!).ToList();
        }
    }    
    internal class ArrayOfFloatNullableToListOfObject : Conversion<float?[]?, List<object?>?>
    {
        protected override List<object?>? Converter(float?[]? value)
        {
            if (value is null)
                return null;

            return value.Select(item => (object?)Conversion<float?, double?>.Convert(item)).ToList();
        }
    }    
    internal class ListOfFloatNullableToListOfObject : Conversion<List<float?>?, List<object?>?>
    {
        protected override List<object?>? Converter(List<float?>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => (object?)Conversion<float?, double?>.Convert(item)).ToList();
        }
    }    
    internal class ListOfObjectToArrayOfDouble : Conversion<List<object>?, double[]?>
    {
        protected override double[]? Converter(List<object>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => Conversion<double, double>.Convert((double)item)!).ToArray();
        }
    }    
    internal class ListOfObjectToListOfDouble : Conversion<List<object>?, List<double>?>
    {
        protected override List<double>? Converter(List<object>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => Conversion<double, double>.Convert((double)item)!).ToList();
        }
    }    
    internal class ArrayOfDoubleToListOfObject : Conversion<double[]?, List<object>?>
    {
        protected override List<object>? Converter(double[]? value)
        {
            if (value is null)
                return null;

            return value.Select(item => (object)Conversion<double, double>.Convert(item)!).ToList();
        }
    }    
    internal class ListOfDoubleToListOfObject : Conversion<List<double>?, List<object>?>
    {
        protected override List<object>? Converter(List<double>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => (object)Conversion<double, double>.Convert(item)!).ToList();
        }
    }    
    internal class ListOfObjectToArrayOfDoubleNullable : Conversion<List<object?>?, double?[]?>
    {
        protected override double?[]? Converter(List<object?>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => Conversion<double?, double?>.Convert((double?)item)!).ToArray();
        }
    }    
    internal class ListOfObjectToListOfDoubleNullable : Conversion<List<object?>?, List<double?>?>
    {
        protected override List<double?>? Converter(List<object?>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => Conversion<double?, double?>.Convert((double?)item)!).ToList();
        }
    }    
    internal class ArrayOfDoubleNullableToListOfObject : Conversion<double?[]?, List<object?>?>
    {
        protected override List<object?>? Converter(double?[]? value)
        {
            if (value is null)
                return null;

            return value.Select(item => (object?)Conversion<double?, double?>.Convert(item)).ToList();
        }
    }    
    internal class ListOfDoubleNullableToListOfObject : Conversion<List<double?>?, List<object?>?>
    {
        protected override List<object?>? Converter(List<double?>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => (object?)Conversion<double?, double?>.Convert(item)).ToList();
        }
    }    
    internal class ListOfObjectToArrayOfChar : Conversion<List<object>?, char[]?>
    {
        protected override char[]? Converter(List<object>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => Conversion<string, char>.Convert((string)item)!).ToArray();
        }
    }    
    internal class ListOfObjectToListOfChar : Conversion<List<object>?, List<char>?>
    {
        protected override List<char>? Converter(List<object>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => Conversion<string, char>.Convert((string)item)!).ToList();
        }
    }    
    internal class ArrayOfCharToListOfObject : Conversion<char[]?, List<object>?>
    {
        protected override List<object>? Converter(char[]? value)
        {
            if (value is null)
                return null;

            return value.Select(item => (object)Conversion<char, string>.Convert(item)!).ToList();
        }
    }    
    internal class ListOfCharToListOfObject : Conversion<List<char>?, List<object>?>
    {
        protected override List<object>? Converter(List<char>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => (object)Conversion<char, string>.Convert(item)!).ToList();
        }
    }    
    internal class ListOfObjectToArrayOfCharNullable : Conversion<List<object?>?, char?[]?>
    {
        protected override char?[]? Converter(List<object?>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => Conversion<string?, char?>.Convert((string?)item)).ToArray();
        }
    }    
    internal class ListOfObjectToListOfCharNullable : Conversion<List<object?>?, List<char?>?>
    {
        protected override List<char?>? Converter(List<object?>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => Conversion<string?, char?>.Convert((string?)item)).ToList();
        }
    }    
    internal class ArrayOfCharNullableToListOfObject : Conversion<char?[]?, List<object?>?>
    {
        protected override List<object?>? Converter(char?[]? value)
        {
            if (value is null)
                return null;

            return value.Select(item => (object?)Conversion<char?, string>.Convert(item)).ToList();
        }
    }    
    internal class ListOfCharNullableToListOfObject : Conversion<List<char?>?, List<object?>?>
    {
        protected override List<object?>? Converter(List<char?>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => (object?)Conversion<char?, string>.Convert(item)).ToList();
        }
    }    
    internal class ListOfObjectToArrayOfString : Conversion<List<object?>?, string?[]?>
    {
        protected override string?[]? Converter(List<object?>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => Conversion<string?, string>.Convert((string?)item)).ToArray();
        }
    }    
    internal class ListOfObjectToListOfString : Conversion<List<object?>?, List<string?>?>
    {
        protected override List<string?>? Converter(List<object?>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => Conversion<string?, string>.Convert((string?)item)).ToList();
        }
    }    
    internal class ArrayOfStringToListOfObject : Conversion<string?[]?, List<object?>?>
    {
        protected override List<object?>? Converter(string?[]? value)
        {
            if (value is null)
                return null;

            return value.Select(item => (object?)Conversion<string, string>.Convert(item)).ToList();
        }
    }    
    internal class ListOfStringToListOfObject : Conversion<List<string?>?, List<object?>?>
    {
        protected override List<object?>? Converter(List<string?>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => (object?)Conversion<string, string>.Convert(item)).ToList();
        }
    }    
    internal class ListOfObjectToArrayOfDateTime : Conversion<List<object>?, DateTime[]?>
    {
        protected override DateTime[]? Converter(List<object>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => Conversion<long, DateTime>.Convert((long)item)!).ToArray();
        }
    }    
    internal class ListOfObjectToListOfDateTime : Conversion<List<object>?, List<DateTime>?>
    {
        protected override List<DateTime>? Converter(List<object>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => Conversion<long, DateTime>.Convert((long)item)!).ToList();
        }
    }    
    internal class ArrayOfDateTimeToListOfObject : Conversion<DateTime[]?, List<object>?>
    {
        protected override List<object>? Converter(DateTime[]? value)
        {
            if (value is null)
                return null;

            return value.Select(item => (object)Conversion<DateTime, long>.Convert(item)!).ToList();
        }
    }    
    internal class ListOfDateTimeToListOfObject : Conversion<List<DateTime>?, List<object>?>
    {
        protected override List<object>? Converter(List<DateTime>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => (object)Conversion<DateTime, long>.Convert(item)!).ToList();
        }
    }    
    internal class ListOfObjectToArrayOfDateTimeNullable : Conversion<List<object?>?, DateTime?[]?>
    {
        protected override DateTime?[]? Converter(List<object?>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => Conversion<long?, DateTime?>.Convert((long?)item)!).ToArray();
        }
    }    
    internal class ListOfObjectToListOfDateTimeNullable : Conversion<List<object?>?, List<DateTime?>?>
    {
        protected override List<DateTime?>? Converter(List<object?>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => Conversion<long?, DateTime?>.Convert((long?)item)!).ToList();
        }
    }    
    internal class ArrayOfDateTimeNullableToListOfObject : Conversion<DateTime?[]?, List<object?>?>
    {
        protected override List<object?>? Converter(DateTime?[]? value)
        {
            if (value is null)
                return null;

            return value.Select(item => (object?)Conversion<DateTime?, long?>.Convert(item)).ToList();
        }
    }    
    internal class ListOfDateTimeNullableToListOfObject : Conversion<List<DateTime?>?, List<object?>?>
    {
        protected override List<object?>? Converter(List<DateTime?>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => (object?)Conversion<DateTime?, long?>.Convert(item)).ToList();
        }
    }    
    internal class ListOfObjectToArrayOfGuid : Conversion<List<object>?, Guid[]?>
    {
        protected override Guid[]? Converter(List<object>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => Conversion<string, Guid>.Convert((string)item)!).ToArray();
        }
    }    
    internal class ListOfObjectToListOfGuid : Conversion<List<object>?, List<Guid>?>
    {
        protected override List<Guid>? Converter(List<object>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => Conversion<string, Guid>.Convert((string)item)!).ToList();
        }
    }    
    internal class ArrayOfGuidToListOfObject : Conversion<Guid[]?, List<object>?>
    {
        protected override List<object>? Converter(Guid[]? value)
        {
            if (value is null)
                return null;

            return value.Select(item => (object)Conversion<Guid, string>.Convert(item)!).ToList();
        }
    }    
    internal class ListOfGuidToListOfObject : Conversion<List<Guid>?, List<object>?>
    {
        protected override List<object>? Converter(List<Guid>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => (object)Conversion<Guid, string>.Convert(item)!).ToList();
        }
    }    
    internal class ListOfObjectToArrayOfGuidNullable : Conversion<List<object?>?, Guid?[]?>
    {
        protected override Guid?[]? Converter(List<object?>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => Conversion<string?, Guid?>.Convert((string?)item)).ToArray();
        }
    }    
    internal class ListOfObjectToListOfGuidNullable : Conversion<List<object?>?, List<Guid?>?>
    {
        protected override List<Guid?>? Converter(List<object?>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => Conversion<string?, Guid?>.Convert((string?)item)).ToList();
        }
    }    
    internal class ArrayOfGuidNullableToListOfObject : Conversion<Guid?[]?, List<object?>?>
    {
        protected override List<object?>? Converter(Guid?[]? value)
        {
            if (value is null)
                return null;

            return value.Select(item => (object?)Conversion<Guid?, string>.Convert(item)).ToList();
        }
    }    
    internal class ListOfGuidNullableToListOfObject : Conversion<List<Guid?>?, List<object?>?>
    {
        protected override List<object?>? Converter(List<Guid?>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => (object?)Conversion<Guid?, string>.Convert(item)).ToList();
        }
    }    
    internal class ListOfObjectToArrayOfDecimal : Conversion<List<object>?, decimal[]?>
    {
        protected override decimal[]? Converter(List<object>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => Conversion<long, decimal>.Convert((long)item)!).ToArray();
        }
    }    
    internal class ListOfObjectToListOfDecimal : Conversion<List<object>?, List<decimal>?>
    {
        protected override List<decimal>? Converter(List<object>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => Conversion<long, decimal>.Convert((long)item)!).ToList();
        }
    }    
    internal class ArrayOfDecimalToListOfObject : Conversion<decimal[]?, List<object>?>
    {
        protected override List<object>? Converter(decimal[]? value)
        {
            if (value is null)
                return null;

            return value.Select(item => (object)Conversion<decimal, long>.Convert(item)!).ToList();
        }
    }    
    internal class ListOfDecimalToListOfObject : Conversion<List<decimal>?, List<object>?>
    {
        protected override List<object>? Converter(List<decimal>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => (object)Conversion<decimal, long>.Convert(item)!).ToList();
        }
    }    
    internal class ListOfObjectToArrayOfDecimalNullable : Conversion<List<object?>?, decimal?[]?>
    {
        protected override decimal?[]? Converter(List<object?>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => Conversion<long?, decimal?>.Convert((long?)item)!).ToArray();
        }
    }    
    internal class ListOfObjectToListOfDecimalNullable : Conversion<List<object?>?, List<decimal?>?>
    {
        protected override List<decimal?>? Converter(List<object?>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => Conversion<long?, decimal?>.Convert((long?)item)!).ToList();
        }
    }    
    internal class ArrayOfDecimalNullableToListOfObject : Conversion<decimal?[]?, List<object?>?>
    {
        protected override List<object?>? Converter(decimal?[]? value)
        {
            if (value is null)
                return null;

            return value.Select(item => (object?)Conversion<decimal?, long?>.Convert(item)).ToList();
        }
    }    
    internal class ListOfDecimalNullableToListOfObject : Conversion<List<decimal?>?, List<object?>?>
    {
        protected override List<object?>? Converter(List<decimal?>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => (object?)Conversion<decimal?, long?>.Convert(item)).ToList();
        }
    }    
    internal class ListOfObjectToArrayOfCompressedString : Conversion<List<object?>?, CompressedString?[]?>
    {
        protected override CompressedString?[]? Converter(List<object?>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => Conversion<byte[]?, CompressedString>.Convert((byte[]?)item)).ToArray();
        }
    }    
    internal class ListOfObjectToListOfCompressedString : Conversion<List<object?>?, List<CompressedString?>?>
    {
        protected override List<CompressedString?>? Converter(List<object?>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => Conversion<byte[]?, CompressedString>.Convert((byte[]?)item)).ToList();
        }
    }    
    internal class ArrayOfCompressedStringToListOfObject : Conversion<CompressedString?[]?, List<object?>?>
    {
        protected override List<object?>? Converter(CompressedString?[]? value)
        {
            if (value is null)
                return null;

            return value.Select(item => (object?)Conversion<CompressedString, byte[]>.Convert(item)).ToList();
        }
    }    
    internal class ListOfCompressedStringToListOfObject : Conversion<List<CompressedString?>?, List<object?>?>
    {
        protected override List<object?>? Converter(List<CompressedString?>? value)
        {
            if (value is null)
                return null;

            return value.Select(item => (object?)Conversion<CompressedString, byte[]>.Convert(item)).ToList();
        }
    }    
          
    #endregion

    #region Dictionary<TKey, TValue>

    internal class DictOfObjectObjectToDictOfBoolBool : Conversion<string?, Dictionary<bool, bool>?>
    {
        protected override Dictionary<bool, bool>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<bool, bool>>()?.ToDictionary(item => Conversion<bool, bool>.Convert((bool)item.Key), item => Conversion<bool, bool>.Convert((bool)item.Value)!);
        }
    }    
    internal class DictOfBoolBoolToDictOfObjectObject : Conversion<Dictionary<bool, bool>?, string?>
    {
        protected override string? Converter(Dictionary<bool, bool>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<bool, bool>.Convert(item.Key), item => (object)Conversion<bool, bool>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfBoolBoolNullable : Conversion<string?, Dictionary<bool, bool?>?>
    {
        protected override Dictionary<bool, bool?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<bool, bool?>>()?.ToDictionary(item => Conversion<bool, bool>.Convert((bool)item.Key), item => Conversion<bool?, bool?>.Convert((bool?)item.Value)!);
        }
    }    
    internal class DictOfBoolBoolNullableToDictOfObjectObject : Conversion<Dictionary<bool, bool?>?, string?>
    {
        protected override string? Converter(Dictionary<bool, bool?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<bool, bool>.Convert(item.Key), item => (object?)Conversion<bool?, bool?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfBoolSbyte : Conversion<string?, Dictionary<bool, sbyte>?>
    {
        protected override Dictionary<bool, sbyte>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<bool, long>>()?.ToDictionary(item => Conversion<bool, bool>.Convert((bool)item.Key), item => Conversion<long, sbyte>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfBoolSbyteToDictOfObjectObject : Conversion<Dictionary<bool, sbyte>?, string?>
    {
        protected override string? Converter(Dictionary<bool, sbyte>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<bool, bool>.Convert(item.Key), item => (object)Conversion<sbyte, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfBoolSbyteNullable : Conversion<string?, Dictionary<bool, sbyte?>?>
    {
        protected override Dictionary<bool, sbyte?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<bool, long?>>()?.ToDictionary(item => Conversion<bool, bool>.Convert((bool)item.Key), item => Conversion<long?, sbyte?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfBoolSbyteNullableToDictOfObjectObject : Conversion<Dictionary<bool, sbyte?>?, string?>
    {
        protected override string? Converter(Dictionary<bool, sbyte?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<bool, bool>.Convert(item.Key), item => (object?)Conversion<sbyte?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfBoolShort : Conversion<string?, Dictionary<bool, short>?>
    {
        protected override Dictionary<bool, short>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<bool, long>>()?.ToDictionary(item => Conversion<bool, bool>.Convert((bool)item.Key), item => Conversion<long, short>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfBoolShortToDictOfObjectObject : Conversion<Dictionary<bool, short>?, string?>
    {
        protected override string? Converter(Dictionary<bool, short>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<bool, bool>.Convert(item.Key), item => (object)Conversion<short, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfBoolShortNullable : Conversion<string?, Dictionary<bool, short?>?>
    {
        protected override Dictionary<bool, short?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<bool, long?>>()?.ToDictionary(item => Conversion<bool, bool>.Convert((bool)item.Key), item => Conversion<long?, short?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfBoolShortNullableToDictOfObjectObject : Conversion<Dictionary<bool, short?>?, string?>
    {
        protected override string? Converter(Dictionary<bool, short?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<bool, bool>.Convert(item.Key), item => (object?)Conversion<short?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfBoolInt : Conversion<string?, Dictionary<bool, int>?>
    {
        protected override Dictionary<bool, int>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<bool, long>>()?.ToDictionary(item => Conversion<bool, bool>.Convert((bool)item.Key), item => Conversion<long, int>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfBoolIntToDictOfObjectObject : Conversion<Dictionary<bool, int>?, string?>
    {
        protected override string? Converter(Dictionary<bool, int>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<bool, bool>.Convert(item.Key), item => (object)Conversion<int, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfBoolIntNullable : Conversion<string?, Dictionary<bool, int?>?>
    {
        protected override Dictionary<bool, int?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<bool, long?>>()?.ToDictionary(item => Conversion<bool, bool>.Convert((bool)item.Key), item => Conversion<long?, int?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfBoolIntNullableToDictOfObjectObject : Conversion<Dictionary<bool, int?>?, string?>
    {
        protected override string? Converter(Dictionary<bool, int?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<bool, bool>.Convert(item.Key), item => (object?)Conversion<int?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfBoolLong : Conversion<string?, Dictionary<bool, long>?>
    {
        protected override Dictionary<bool, long>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<bool, long>>()?.ToDictionary(item => Conversion<bool, bool>.Convert((bool)item.Key), item => Conversion<long, long>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfBoolLongToDictOfObjectObject : Conversion<Dictionary<bool, long>?, string?>
    {
        protected override string? Converter(Dictionary<bool, long>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<bool, bool>.Convert(item.Key), item => (object)Conversion<long, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfBoolLongNullable : Conversion<string?, Dictionary<bool, long?>?>
    {
        protected override Dictionary<bool, long?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<bool, long?>>()?.ToDictionary(item => Conversion<bool, bool>.Convert((bool)item.Key), item => Conversion<long?, long?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfBoolLongNullableToDictOfObjectObject : Conversion<Dictionary<bool, long?>?, string?>
    {
        protected override string? Converter(Dictionary<bool, long?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<bool, bool>.Convert(item.Key), item => (object?)Conversion<long?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfBoolFloat : Conversion<string?, Dictionary<bool, float>?>
    {
        protected override Dictionary<bool, float>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<bool, double>>()?.ToDictionary(item => Conversion<bool, bool>.Convert((bool)item.Key), item => Conversion<double, float>.Convert((double)item.Value)!);
        }
    }    
    internal class DictOfBoolFloatToDictOfObjectObject : Conversion<Dictionary<bool, float>?, string?>
    {
        protected override string? Converter(Dictionary<bool, float>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<bool, bool>.Convert(item.Key), item => (object)Conversion<float, double>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfBoolFloatNullable : Conversion<string?, Dictionary<bool, float?>?>
    {
        protected override Dictionary<bool, float?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<bool, double?>>()?.ToDictionary(item => Conversion<bool, bool>.Convert((bool)item.Key), item => Conversion<double?, float?>.Convert((double?)item.Value)!);
        }
    }    
    internal class DictOfBoolFloatNullableToDictOfObjectObject : Conversion<Dictionary<bool, float?>?, string?>
    {
        protected override string? Converter(Dictionary<bool, float?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<bool, bool>.Convert(item.Key), item => (object?)Conversion<float?, double?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfBoolDouble : Conversion<string?, Dictionary<bool, double>?>
    {
        protected override Dictionary<bool, double>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<bool, double>>()?.ToDictionary(item => Conversion<bool, bool>.Convert((bool)item.Key), item => Conversion<double, double>.Convert((double)item.Value)!);
        }
    }    
    internal class DictOfBoolDoubleToDictOfObjectObject : Conversion<Dictionary<bool, double>?, string?>
    {
        protected override string? Converter(Dictionary<bool, double>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<bool, bool>.Convert(item.Key), item => (object)Conversion<double, double>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfBoolDoubleNullable : Conversion<string?, Dictionary<bool, double?>?>
    {
        protected override Dictionary<bool, double?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<bool, double?>>()?.ToDictionary(item => Conversion<bool, bool>.Convert((bool)item.Key), item => Conversion<double?, double?>.Convert((double?)item.Value)!);
        }
    }    
    internal class DictOfBoolDoubleNullableToDictOfObjectObject : Conversion<Dictionary<bool, double?>?, string?>
    {
        protected override string? Converter(Dictionary<bool, double?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<bool, bool>.Convert(item.Key), item => (object?)Conversion<double?, double?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfBoolChar : Conversion<string?, Dictionary<bool, char>?>
    {
        protected override Dictionary<bool, char>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<bool, string>>()?.ToDictionary(item => Conversion<bool, bool>.Convert((bool)item.Key), item => Conversion<string, char>.Convert((string)item.Value)!);
        }
    }    
    internal class DictOfBoolCharToDictOfObjectObject : Conversion<Dictionary<bool, char>?, string?>
    {
        protected override string? Converter(Dictionary<bool, char>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<bool, bool>.Convert(item.Key), item => (object)Conversion<char, string>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfBoolCharNullable : Conversion<string?, Dictionary<bool, char?>?>
    {
        protected override Dictionary<bool, char?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<bool, string>>()?.ToDictionary(item => Conversion<bool, bool>.Convert((bool)item.Key), item => Conversion<string, char?>.Convert((string)item.Value));
        }
    }    
    internal class DictOfBoolCharNullableToDictOfObjectObject : Conversion<Dictionary<bool, char?>?, string?>
    {
        protected override string? Converter(Dictionary<bool, char?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<bool, bool>.Convert(item.Key), item => (object?)Conversion<char?, string>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfBoolString : Conversion<string?, Dictionary<bool, string?>?>
    {
        protected override Dictionary<bool, string?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<bool, string>>()?.ToDictionary(item => Conversion<bool, bool>.Convert((bool)item.Key), item => Conversion<string, string?>.Convert((string)item.Value));
        }
    }    
    internal class DictOfBoolStringToDictOfObjectObject : Conversion<Dictionary<bool, string?>?, string?>
    {
        protected override string? Converter(Dictionary<bool, string?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<bool, bool>.Convert(item.Key), item => (object?)Conversion<string, string>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfBoolDateTime : Conversion<string?, Dictionary<bool, DateTime>?>
    {
        protected override Dictionary<bool, DateTime>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<bool, long>>()?.ToDictionary(item => Conversion<bool, bool>.Convert((bool)item.Key), item => Conversion<long, DateTime>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfBoolDateTimeToDictOfObjectObject : Conversion<Dictionary<bool, DateTime>?, string?>
    {
        protected override string? Converter(Dictionary<bool, DateTime>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<bool, bool>.Convert(item.Key), item => (object)Conversion<DateTime, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfBoolDateTimeNullable : Conversion<string?, Dictionary<bool, DateTime?>?>
    {
        protected override Dictionary<bool, DateTime?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<bool, long?>>()?.ToDictionary(item => Conversion<bool, bool>.Convert((bool)item.Key), item => Conversion<long?, DateTime?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfBoolDateTimeNullableToDictOfObjectObject : Conversion<Dictionary<bool, DateTime?>?, string?>
    {
        protected override string? Converter(Dictionary<bool, DateTime?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<bool, bool>.Convert(item.Key), item => (object?)Conversion<DateTime?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfBoolGuid : Conversion<string?, Dictionary<bool, Guid>?>
    {
        protected override Dictionary<bool, Guid>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<bool, string>>()?.ToDictionary(item => Conversion<bool, bool>.Convert((bool)item.Key), item => Conversion<string, Guid>.Convert((string)item.Value)!);
        }
    }    
    internal class DictOfBoolGuidToDictOfObjectObject : Conversion<Dictionary<bool, Guid>?, string?>
    {
        protected override string? Converter(Dictionary<bool, Guid>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<bool, bool>.Convert(item.Key), item => (object)Conversion<Guid, string>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfBoolGuidNullable : Conversion<string?, Dictionary<bool, Guid?>?>
    {
        protected override Dictionary<bool, Guid?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<bool, string>>()?.ToDictionary(item => Conversion<bool, bool>.Convert((bool)item.Key), item => Conversion<string, Guid?>.Convert((string)item.Value));
        }
    }    
    internal class DictOfBoolGuidNullableToDictOfObjectObject : Conversion<Dictionary<bool, Guid?>?, string?>
    {
        protected override string? Converter(Dictionary<bool, Guid?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<bool, bool>.Convert(item.Key), item => (object?)Conversion<Guid?, string>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfBoolDecimal : Conversion<string?, Dictionary<bool, decimal>?>
    {
        protected override Dictionary<bool, decimal>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<bool, long>>()?.ToDictionary(item => Conversion<bool, bool>.Convert((bool)item.Key), item => Conversion<long, decimal>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfBoolDecimalToDictOfObjectObject : Conversion<Dictionary<bool, decimal>?, string?>
    {
        protected override string? Converter(Dictionary<bool, decimal>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<bool, bool>.Convert(item.Key), item => (object)Conversion<decimal, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfBoolDecimalNullable : Conversion<string?, Dictionary<bool, decimal?>?>
    {
        protected override Dictionary<bool, decimal?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<bool, long?>>()?.ToDictionary(item => Conversion<bool, bool>.Convert((bool)item.Key), item => Conversion<long?, decimal?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfBoolDecimalNullableToDictOfObjectObject : Conversion<Dictionary<bool, decimal?>?, string?>
    {
        protected override string? Converter(Dictionary<bool, decimal?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<bool, bool>.Convert(item.Key), item => (object?)Conversion<decimal?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfBoolCompressedString : Conversion<string?, Dictionary<bool, CompressedString?>?>
    {
        protected override Dictionary<bool, CompressedString?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<bool, byte[]>>()?.ToDictionary(item => Conversion<bool, bool>.Convert((bool)item.Key), item => Conversion<byte[], CompressedString?>.Convert((byte[])item.Value));
        }
    }    
    internal class DictOfBoolCompressedStringToDictOfObjectObject : Conversion<Dictionary<bool, CompressedString?>?, string?>
    {
        protected override string? Converter(Dictionary<bool, CompressedString?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<bool, bool>.Convert(item.Key), item => (object?)Conversion<CompressedString, byte[]>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfSbyteBool : Conversion<string?, Dictionary<sbyte, bool>?>
    {
        protected override Dictionary<sbyte, bool>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, bool>>()?.ToDictionary(item => Conversion<long, sbyte>.Convert((long)item.Key), item => Conversion<bool, bool>.Convert((bool)item.Value)!);
        }
    }    
    internal class DictOfSbyteBoolToDictOfObjectObject : Conversion<Dictionary<sbyte, bool>?, string?>
    {
        protected override string? Converter(Dictionary<sbyte, bool>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<sbyte, long>.Convert(item.Key), item => (object)Conversion<bool, bool>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfSbyteBoolNullable : Conversion<string?, Dictionary<sbyte, bool?>?>
    {
        protected override Dictionary<sbyte, bool?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, bool?>>()?.ToDictionary(item => Conversion<long, sbyte>.Convert((long)item.Key), item => Conversion<bool?, bool?>.Convert((bool?)item.Value)!);
        }
    }    
    internal class DictOfSbyteBoolNullableToDictOfObjectObject : Conversion<Dictionary<sbyte, bool?>?, string?>
    {
        protected override string? Converter(Dictionary<sbyte, bool?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<sbyte, long>.Convert(item.Key), item => (object?)Conversion<bool?, bool?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfSbyteSbyte : Conversion<string?, Dictionary<sbyte, sbyte>?>
    {
        protected override Dictionary<sbyte, sbyte>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long>>()?.ToDictionary(item => Conversion<long, sbyte>.Convert((long)item.Key), item => Conversion<long, sbyte>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfSbyteSbyteToDictOfObjectObject : Conversion<Dictionary<sbyte, sbyte>?, string?>
    {
        protected override string? Converter(Dictionary<sbyte, sbyte>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<sbyte, long>.Convert(item.Key), item => (object)Conversion<sbyte, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfSbyteSbyteNullable : Conversion<string?, Dictionary<sbyte, sbyte?>?>
    {
        protected override Dictionary<sbyte, sbyte?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long?>>()?.ToDictionary(item => Conversion<long, sbyte>.Convert((long)item.Key), item => Conversion<long?, sbyte?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfSbyteSbyteNullableToDictOfObjectObject : Conversion<Dictionary<sbyte, sbyte?>?, string?>
    {
        protected override string? Converter(Dictionary<sbyte, sbyte?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<sbyte, long>.Convert(item.Key), item => (object?)Conversion<sbyte?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfSbyteShort : Conversion<string?, Dictionary<sbyte, short>?>
    {
        protected override Dictionary<sbyte, short>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long>>()?.ToDictionary(item => Conversion<long, sbyte>.Convert((long)item.Key), item => Conversion<long, short>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfSbyteShortToDictOfObjectObject : Conversion<Dictionary<sbyte, short>?, string?>
    {
        protected override string? Converter(Dictionary<sbyte, short>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<sbyte, long>.Convert(item.Key), item => (object)Conversion<short, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfSbyteShortNullable : Conversion<string?, Dictionary<sbyte, short?>?>
    {
        protected override Dictionary<sbyte, short?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long?>>()?.ToDictionary(item => Conversion<long, sbyte>.Convert((long)item.Key), item => Conversion<long?, short?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfSbyteShortNullableToDictOfObjectObject : Conversion<Dictionary<sbyte, short?>?, string?>
    {
        protected override string? Converter(Dictionary<sbyte, short?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<sbyte, long>.Convert(item.Key), item => (object?)Conversion<short?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfSbyteInt : Conversion<string?, Dictionary<sbyte, int>?>
    {
        protected override Dictionary<sbyte, int>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long>>()?.ToDictionary(item => Conversion<long, sbyte>.Convert((long)item.Key), item => Conversion<long, int>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfSbyteIntToDictOfObjectObject : Conversion<Dictionary<sbyte, int>?, string?>
    {
        protected override string? Converter(Dictionary<sbyte, int>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<sbyte, long>.Convert(item.Key), item => (object)Conversion<int, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfSbyteIntNullable : Conversion<string?, Dictionary<sbyte, int?>?>
    {
        protected override Dictionary<sbyte, int?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long?>>()?.ToDictionary(item => Conversion<long, sbyte>.Convert((long)item.Key), item => Conversion<long?, int?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfSbyteIntNullableToDictOfObjectObject : Conversion<Dictionary<sbyte, int?>?, string?>
    {
        protected override string? Converter(Dictionary<sbyte, int?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<sbyte, long>.Convert(item.Key), item => (object?)Conversion<int?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfSbyteLong : Conversion<string?, Dictionary<sbyte, long>?>
    {
        protected override Dictionary<sbyte, long>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long>>()?.ToDictionary(item => Conversion<long, sbyte>.Convert((long)item.Key), item => Conversion<long, long>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfSbyteLongToDictOfObjectObject : Conversion<Dictionary<sbyte, long>?, string?>
    {
        protected override string? Converter(Dictionary<sbyte, long>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<sbyte, long>.Convert(item.Key), item => (object)Conversion<long, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfSbyteLongNullable : Conversion<string?, Dictionary<sbyte, long?>?>
    {
        protected override Dictionary<sbyte, long?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long?>>()?.ToDictionary(item => Conversion<long, sbyte>.Convert((long)item.Key), item => Conversion<long?, long?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfSbyteLongNullableToDictOfObjectObject : Conversion<Dictionary<sbyte, long?>?, string?>
    {
        protected override string? Converter(Dictionary<sbyte, long?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<sbyte, long>.Convert(item.Key), item => (object?)Conversion<long?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfSbyteFloat : Conversion<string?, Dictionary<sbyte, float>?>
    {
        protected override Dictionary<sbyte, float>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, double>>()?.ToDictionary(item => Conversion<long, sbyte>.Convert((long)item.Key), item => Conversion<double, float>.Convert((double)item.Value)!);
        }
    }    
    internal class DictOfSbyteFloatToDictOfObjectObject : Conversion<Dictionary<sbyte, float>?, string?>
    {
        protected override string? Converter(Dictionary<sbyte, float>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<sbyte, long>.Convert(item.Key), item => (object)Conversion<float, double>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfSbyteFloatNullable : Conversion<string?, Dictionary<sbyte, float?>?>
    {
        protected override Dictionary<sbyte, float?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, double?>>()?.ToDictionary(item => Conversion<long, sbyte>.Convert((long)item.Key), item => Conversion<double?, float?>.Convert((double?)item.Value)!);
        }
    }    
    internal class DictOfSbyteFloatNullableToDictOfObjectObject : Conversion<Dictionary<sbyte, float?>?, string?>
    {
        protected override string? Converter(Dictionary<sbyte, float?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<sbyte, long>.Convert(item.Key), item => (object?)Conversion<float?, double?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfSbyteDouble : Conversion<string?, Dictionary<sbyte, double>?>
    {
        protected override Dictionary<sbyte, double>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, double>>()?.ToDictionary(item => Conversion<long, sbyte>.Convert((long)item.Key), item => Conversion<double, double>.Convert((double)item.Value)!);
        }
    }    
    internal class DictOfSbyteDoubleToDictOfObjectObject : Conversion<Dictionary<sbyte, double>?, string?>
    {
        protected override string? Converter(Dictionary<sbyte, double>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<sbyte, long>.Convert(item.Key), item => (object)Conversion<double, double>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfSbyteDoubleNullable : Conversion<string?, Dictionary<sbyte, double?>?>
    {
        protected override Dictionary<sbyte, double?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, double?>>()?.ToDictionary(item => Conversion<long, sbyte>.Convert((long)item.Key), item => Conversion<double?, double?>.Convert((double?)item.Value)!);
        }
    }    
    internal class DictOfSbyteDoubleNullableToDictOfObjectObject : Conversion<Dictionary<sbyte, double?>?, string?>
    {
        protected override string? Converter(Dictionary<sbyte, double?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<sbyte, long>.Convert(item.Key), item => (object?)Conversion<double?, double?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfSbyteChar : Conversion<string?, Dictionary<sbyte, char>?>
    {
        protected override Dictionary<sbyte, char>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, string>>()?.ToDictionary(item => Conversion<long, sbyte>.Convert((long)item.Key), item => Conversion<string, char>.Convert((string)item.Value)!);
        }
    }    
    internal class DictOfSbyteCharToDictOfObjectObject : Conversion<Dictionary<sbyte, char>?, string?>
    {
        protected override string? Converter(Dictionary<sbyte, char>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<sbyte, long>.Convert(item.Key), item => (object)Conversion<char, string>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfSbyteCharNullable : Conversion<string?, Dictionary<sbyte, char?>?>
    {
        protected override Dictionary<sbyte, char?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, string>>()?.ToDictionary(item => Conversion<long, sbyte>.Convert((long)item.Key), item => Conversion<string, char?>.Convert((string)item.Value));
        }
    }    
    internal class DictOfSbyteCharNullableToDictOfObjectObject : Conversion<Dictionary<sbyte, char?>?, string?>
    {
        protected override string? Converter(Dictionary<sbyte, char?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<sbyte, long>.Convert(item.Key), item => (object?)Conversion<char?, string>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfSbyteString : Conversion<string?, Dictionary<sbyte, string?>?>
    {
        protected override Dictionary<sbyte, string?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, string>>()?.ToDictionary(item => Conversion<long, sbyte>.Convert((long)item.Key), item => Conversion<string, string?>.Convert((string)item.Value));
        }
    }    
    internal class DictOfSbyteStringToDictOfObjectObject : Conversion<Dictionary<sbyte, string?>?, string?>
    {
        protected override string? Converter(Dictionary<sbyte, string?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<sbyte, long>.Convert(item.Key), item => (object?)Conversion<string, string>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfSbyteDateTime : Conversion<string?, Dictionary<sbyte, DateTime>?>
    {
        protected override Dictionary<sbyte, DateTime>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long>>()?.ToDictionary(item => Conversion<long, sbyte>.Convert((long)item.Key), item => Conversion<long, DateTime>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfSbyteDateTimeToDictOfObjectObject : Conversion<Dictionary<sbyte, DateTime>?, string?>
    {
        protected override string? Converter(Dictionary<sbyte, DateTime>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<sbyte, long>.Convert(item.Key), item => (object)Conversion<DateTime, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfSbyteDateTimeNullable : Conversion<string?, Dictionary<sbyte, DateTime?>?>
    {
        protected override Dictionary<sbyte, DateTime?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long?>>()?.ToDictionary(item => Conversion<long, sbyte>.Convert((long)item.Key), item => Conversion<long?, DateTime?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfSbyteDateTimeNullableToDictOfObjectObject : Conversion<Dictionary<sbyte, DateTime?>?, string?>
    {
        protected override string? Converter(Dictionary<sbyte, DateTime?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<sbyte, long>.Convert(item.Key), item => (object?)Conversion<DateTime?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfSbyteGuid : Conversion<string?, Dictionary<sbyte, Guid>?>
    {
        protected override Dictionary<sbyte, Guid>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, string>>()?.ToDictionary(item => Conversion<long, sbyte>.Convert((long)item.Key), item => Conversion<string, Guid>.Convert((string)item.Value)!);
        }
    }    
    internal class DictOfSbyteGuidToDictOfObjectObject : Conversion<Dictionary<sbyte, Guid>?, string?>
    {
        protected override string? Converter(Dictionary<sbyte, Guid>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<sbyte, long>.Convert(item.Key), item => (object)Conversion<Guid, string>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfSbyteGuidNullable : Conversion<string?, Dictionary<sbyte, Guid?>?>
    {
        protected override Dictionary<sbyte, Guid?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, string>>()?.ToDictionary(item => Conversion<long, sbyte>.Convert((long)item.Key), item => Conversion<string, Guid?>.Convert((string)item.Value));
        }
    }    
    internal class DictOfSbyteGuidNullableToDictOfObjectObject : Conversion<Dictionary<sbyte, Guid?>?, string?>
    {
        protected override string? Converter(Dictionary<sbyte, Guid?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<sbyte, long>.Convert(item.Key), item => (object?)Conversion<Guid?, string>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfSbyteDecimal : Conversion<string?, Dictionary<sbyte, decimal>?>
    {
        protected override Dictionary<sbyte, decimal>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long>>()?.ToDictionary(item => Conversion<long, sbyte>.Convert((long)item.Key), item => Conversion<long, decimal>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfSbyteDecimalToDictOfObjectObject : Conversion<Dictionary<sbyte, decimal>?, string?>
    {
        protected override string? Converter(Dictionary<sbyte, decimal>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<sbyte, long>.Convert(item.Key), item => (object)Conversion<decimal, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfSbyteDecimalNullable : Conversion<string?, Dictionary<sbyte, decimal?>?>
    {
        protected override Dictionary<sbyte, decimal?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long?>>()?.ToDictionary(item => Conversion<long, sbyte>.Convert((long)item.Key), item => Conversion<long?, decimal?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfSbyteDecimalNullableToDictOfObjectObject : Conversion<Dictionary<sbyte, decimal?>?, string?>
    {
        protected override string? Converter(Dictionary<sbyte, decimal?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<sbyte, long>.Convert(item.Key), item => (object?)Conversion<decimal?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfSbyteCompressedString : Conversion<string?, Dictionary<sbyte, CompressedString?>?>
    {
        protected override Dictionary<sbyte, CompressedString?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, byte[]>>()?.ToDictionary(item => Conversion<long, sbyte>.Convert((long)item.Key), item => Conversion<byte[], CompressedString?>.Convert((byte[])item.Value));
        }
    }    
    internal class DictOfSbyteCompressedStringToDictOfObjectObject : Conversion<Dictionary<sbyte, CompressedString?>?, string?>
    {
        protected override string? Converter(Dictionary<sbyte, CompressedString?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<sbyte, long>.Convert(item.Key), item => (object?)Conversion<CompressedString, byte[]>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfShortBool : Conversion<string?, Dictionary<short, bool>?>
    {
        protected override Dictionary<short, bool>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, bool>>()?.ToDictionary(item => Conversion<long, short>.Convert((long)item.Key), item => Conversion<bool, bool>.Convert((bool)item.Value)!);
        }
    }    
    internal class DictOfShortBoolToDictOfObjectObject : Conversion<Dictionary<short, bool>?, string?>
    {
        protected override string? Converter(Dictionary<short, bool>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<short, long>.Convert(item.Key), item => (object)Conversion<bool, bool>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfShortBoolNullable : Conversion<string?, Dictionary<short, bool?>?>
    {
        protected override Dictionary<short, bool?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, bool?>>()?.ToDictionary(item => Conversion<long, short>.Convert((long)item.Key), item => Conversion<bool?, bool?>.Convert((bool?)item.Value)!);
        }
    }    
    internal class DictOfShortBoolNullableToDictOfObjectObject : Conversion<Dictionary<short, bool?>?, string?>
    {
        protected override string? Converter(Dictionary<short, bool?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<short, long>.Convert(item.Key), item => (object?)Conversion<bool?, bool?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfShortSbyte : Conversion<string?, Dictionary<short, sbyte>?>
    {
        protected override Dictionary<short, sbyte>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long>>()?.ToDictionary(item => Conversion<long, short>.Convert((long)item.Key), item => Conversion<long, sbyte>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfShortSbyteToDictOfObjectObject : Conversion<Dictionary<short, sbyte>?, string?>
    {
        protected override string? Converter(Dictionary<short, sbyte>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<short, long>.Convert(item.Key), item => (object)Conversion<sbyte, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfShortSbyteNullable : Conversion<string?, Dictionary<short, sbyte?>?>
    {
        protected override Dictionary<short, sbyte?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long?>>()?.ToDictionary(item => Conversion<long, short>.Convert((long)item.Key), item => Conversion<long?, sbyte?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfShortSbyteNullableToDictOfObjectObject : Conversion<Dictionary<short, sbyte?>?, string?>
    {
        protected override string? Converter(Dictionary<short, sbyte?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<short, long>.Convert(item.Key), item => (object?)Conversion<sbyte?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfShortShort : Conversion<string?, Dictionary<short, short>?>
    {
        protected override Dictionary<short, short>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long>>()?.ToDictionary(item => Conversion<long, short>.Convert((long)item.Key), item => Conversion<long, short>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfShortShortToDictOfObjectObject : Conversion<Dictionary<short, short>?, string?>
    {
        protected override string? Converter(Dictionary<short, short>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<short, long>.Convert(item.Key), item => (object)Conversion<short, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfShortShortNullable : Conversion<string?, Dictionary<short, short?>?>
    {
        protected override Dictionary<short, short?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long?>>()?.ToDictionary(item => Conversion<long, short>.Convert((long)item.Key), item => Conversion<long?, short?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfShortShortNullableToDictOfObjectObject : Conversion<Dictionary<short, short?>?, string?>
    {
        protected override string? Converter(Dictionary<short, short?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<short, long>.Convert(item.Key), item => (object?)Conversion<short?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfShortInt : Conversion<string?, Dictionary<short, int>?>
    {
        protected override Dictionary<short, int>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long>>()?.ToDictionary(item => Conversion<long, short>.Convert((long)item.Key), item => Conversion<long, int>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfShortIntToDictOfObjectObject : Conversion<Dictionary<short, int>?, string?>
    {
        protected override string? Converter(Dictionary<short, int>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<short, long>.Convert(item.Key), item => (object)Conversion<int, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfShortIntNullable : Conversion<string?, Dictionary<short, int?>?>
    {
        protected override Dictionary<short, int?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long?>>()?.ToDictionary(item => Conversion<long, short>.Convert((long)item.Key), item => Conversion<long?, int?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfShortIntNullableToDictOfObjectObject : Conversion<Dictionary<short, int?>?, string?>
    {
        protected override string? Converter(Dictionary<short, int?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<short, long>.Convert(item.Key), item => (object?)Conversion<int?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfShortLong : Conversion<string?, Dictionary<short, long>?>
    {
        protected override Dictionary<short, long>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long>>()?.ToDictionary(item => Conversion<long, short>.Convert((long)item.Key), item => Conversion<long, long>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfShortLongToDictOfObjectObject : Conversion<Dictionary<short, long>?, string?>
    {
        protected override string? Converter(Dictionary<short, long>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<short, long>.Convert(item.Key), item => (object)Conversion<long, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfShortLongNullable : Conversion<string?, Dictionary<short, long?>?>
    {
        protected override Dictionary<short, long?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long?>>()?.ToDictionary(item => Conversion<long, short>.Convert((long)item.Key), item => Conversion<long?, long?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfShortLongNullableToDictOfObjectObject : Conversion<Dictionary<short, long?>?, string?>
    {
        protected override string? Converter(Dictionary<short, long?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<short, long>.Convert(item.Key), item => (object?)Conversion<long?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfShortFloat : Conversion<string?, Dictionary<short, float>?>
    {
        protected override Dictionary<short, float>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, double>>()?.ToDictionary(item => Conversion<long, short>.Convert((long)item.Key), item => Conversion<double, float>.Convert((double)item.Value)!);
        }
    }    
    internal class DictOfShortFloatToDictOfObjectObject : Conversion<Dictionary<short, float>?, string?>
    {
        protected override string? Converter(Dictionary<short, float>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<short, long>.Convert(item.Key), item => (object)Conversion<float, double>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfShortFloatNullable : Conversion<string?, Dictionary<short, float?>?>
    {
        protected override Dictionary<short, float?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, double?>>()?.ToDictionary(item => Conversion<long, short>.Convert((long)item.Key), item => Conversion<double?, float?>.Convert((double?)item.Value)!);
        }
    }    
    internal class DictOfShortFloatNullableToDictOfObjectObject : Conversion<Dictionary<short, float?>?, string?>
    {
        protected override string? Converter(Dictionary<short, float?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<short, long>.Convert(item.Key), item => (object?)Conversion<float?, double?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfShortDouble : Conversion<string?, Dictionary<short, double>?>
    {
        protected override Dictionary<short, double>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, double>>()?.ToDictionary(item => Conversion<long, short>.Convert((long)item.Key), item => Conversion<double, double>.Convert((double)item.Value)!);
        }
    }    
    internal class DictOfShortDoubleToDictOfObjectObject : Conversion<Dictionary<short, double>?, string?>
    {
        protected override string? Converter(Dictionary<short, double>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<short, long>.Convert(item.Key), item => (object)Conversion<double, double>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfShortDoubleNullable : Conversion<string?, Dictionary<short, double?>?>
    {
        protected override Dictionary<short, double?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, double?>>()?.ToDictionary(item => Conversion<long, short>.Convert((long)item.Key), item => Conversion<double?, double?>.Convert((double?)item.Value)!);
        }
    }    
    internal class DictOfShortDoubleNullableToDictOfObjectObject : Conversion<Dictionary<short, double?>?, string?>
    {
        protected override string? Converter(Dictionary<short, double?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<short, long>.Convert(item.Key), item => (object?)Conversion<double?, double?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfShortChar : Conversion<string?, Dictionary<short, char>?>
    {
        protected override Dictionary<short, char>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, string>>()?.ToDictionary(item => Conversion<long, short>.Convert((long)item.Key), item => Conversion<string, char>.Convert((string)item.Value)!);
        }
    }    
    internal class DictOfShortCharToDictOfObjectObject : Conversion<Dictionary<short, char>?, string?>
    {
        protected override string? Converter(Dictionary<short, char>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<short, long>.Convert(item.Key), item => (object)Conversion<char, string>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfShortCharNullable : Conversion<string?, Dictionary<short, char?>?>
    {
        protected override Dictionary<short, char?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, string>>()?.ToDictionary(item => Conversion<long, short>.Convert((long)item.Key), item => Conversion<string, char?>.Convert((string)item.Value));
        }
    }    
    internal class DictOfShortCharNullableToDictOfObjectObject : Conversion<Dictionary<short, char?>?, string?>
    {
        protected override string? Converter(Dictionary<short, char?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<short, long>.Convert(item.Key), item => (object?)Conversion<char?, string>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfShortString : Conversion<string?, Dictionary<short, string?>?>
    {
        protected override Dictionary<short, string?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, string>>()?.ToDictionary(item => Conversion<long, short>.Convert((long)item.Key), item => Conversion<string, string?>.Convert((string)item.Value));
        }
    }    
    internal class DictOfShortStringToDictOfObjectObject : Conversion<Dictionary<short, string?>?, string?>
    {
        protected override string? Converter(Dictionary<short, string?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<short, long>.Convert(item.Key), item => (object?)Conversion<string, string>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfShortDateTime : Conversion<string?, Dictionary<short, DateTime>?>
    {
        protected override Dictionary<short, DateTime>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long>>()?.ToDictionary(item => Conversion<long, short>.Convert((long)item.Key), item => Conversion<long, DateTime>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfShortDateTimeToDictOfObjectObject : Conversion<Dictionary<short, DateTime>?, string?>
    {
        protected override string? Converter(Dictionary<short, DateTime>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<short, long>.Convert(item.Key), item => (object)Conversion<DateTime, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfShortDateTimeNullable : Conversion<string?, Dictionary<short, DateTime?>?>
    {
        protected override Dictionary<short, DateTime?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long?>>()?.ToDictionary(item => Conversion<long, short>.Convert((long)item.Key), item => Conversion<long?, DateTime?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfShortDateTimeNullableToDictOfObjectObject : Conversion<Dictionary<short, DateTime?>?, string?>
    {
        protected override string? Converter(Dictionary<short, DateTime?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<short, long>.Convert(item.Key), item => (object?)Conversion<DateTime?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfShortGuid : Conversion<string?, Dictionary<short, Guid>?>
    {
        protected override Dictionary<short, Guid>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, string>>()?.ToDictionary(item => Conversion<long, short>.Convert((long)item.Key), item => Conversion<string, Guid>.Convert((string)item.Value)!);
        }
    }    
    internal class DictOfShortGuidToDictOfObjectObject : Conversion<Dictionary<short, Guid>?, string?>
    {
        protected override string? Converter(Dictionary<short, Guid>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<short, long>.Convert(item.Key), item => (object)Conversion<Guid, string>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfShortGuidNullable : Conversion<string?, Dictionary<short, Guid?>?>
    {
        protected override Dictionary<short, Guid?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, string>>()?.ToDictionary(item => Conversion<long, short>.Convert((long)item.Key), item => Conversion<string, Guid?>.Convert((string)item.Value));
        }
    }    
    internal class DictOfShortGuidNullableToDictOfObjectObject : Conversion<Dictionary<short, Guid?>?, string?>
    {
        protected override string? Converter(Dictionary<short, Guid?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<short, long>.Convert(item.Key), item => (object?)Conversion<Guid?, string>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfShortDecimal : Conversion<string?, Dictionary<short, decimal>?>
    {
        protected override Dictionary<short, decimal>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long>>()?.ToDictionary(item => Conversion<long, short>.Convert((long)item.Key), item => Conversion<long, decimal>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfShortDecimalToDictOfObjectObject : Conversion<Dictionary<short, decimal>?, string?>
    {
        protected override string? Converter(Dictionary<short, decimal>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<short, long>.Convert(item.Key), item => (object)Conversion<decimal, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfShortDecimalNullable : Conversion<string?, Dictionary<short, decimal?>?>
    {
        protected override Dictionary<short, decimal?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long?>>()?.ToDictionary(item => Conversion<long, short>.Convert((long)item.Key), item => Conversion<long?, decimal?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfShortDecimalNullableToDictOfObjectObject : Conversion<Dictionary<short, decimal?>?, string?>
    {
        protected override string? Converter(Dictionary<short, decimal?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<short, long>.Convert(item.Key), item => (object?)Conversion<decimal?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfShortCompressedString : Conversion<string?, Dictionary<short, CompressedString?>?>
    {
        protected override Dictionary<short, CompressedString?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, byte[]>>()?.ToDictionary(item => Conversion<long, short>.Convert((long)item.Key), item => Conversion<byte[], CompressedString?>.Convert((byte[])item.Value));
        }
    }    
    internal class DictOfShortCompressedStringToDictOfObjectObject : Conversion<Dictionary<short, CompressedString?>?, string?>
    {
        protected override string? Converter(Dictionary<short, CompressedString?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<short, long>.Convert(item.Key), item => (object?)Conversion<CompressedString, byte[]>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfIntBool : Conversion<string?, Dictionary<int, bool>?>
    {
        protected override Dictionary<int, bool>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, bool>>()?.ToDictionary(item => Conversion<long, int>.Convert((long)item.Key), item => Conversion<bool, bool>.Convert((bool)item.Value)!);
        }
    }    
    internal class DictOfIntBoolToDictOfObjectObject : Conversion<Dictionary<int, bool>?, string?>
    {
        protected override string? Converter(Dictionary<int, bool>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<int, long>.Convert(item.Key), item => (object)Conversion<bool, bool>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfIntBoolNullable : Conversion<string?, Dictionary<int, bool?>?>
    {
        protected override Dictionary<int, bool?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, bool?>>()?.ToDictionary(item => Conversion<long, int>.Convert((long)item.Key), item => Conversion<bool?, bool?>.Convert((bool?)item.Value)!);
        }
    }    
    internal class DictOfIntBoolNullableToDictOfObjectObject : Conversion<Dictionary<int, bool?>?, string?>
    {
        protected override string? Converter(Dictionary<int, bool?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<int, long>.Convert(item.Key), item => (object?)Conversion<bool?, bool?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfIntSbyte : Conversion<string?, Dictionary<int, sbyte>?>
    {
        protected override Dictionary<int, sbyte>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long>>()?.ToDictionary(item => Conversion<long, int>.Convert((long)item.Key), item => Conversion<long, sbyte>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfIntSbyteToDictOfObjectObject : Conversion<Dictionary<int, sbyte>?, string?>
    {
        protected override string? Converter(Dictionary<int, sbyte>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<int, long>.Convert(item.Key), item => (object)Conversion<sbyte, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfIntSbyteNullable : Conversion<string?, Dictionary<int, sbyte?>?>
    {
        protected override Dictionary<int, sbyte?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long?>>()?.ToDictionary(item => Conversion<long, int>.Convert((long)item.Key), item => Conversion<long?, sbyte?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfIntSbyteNullableToDictOfObjectObject : Conversion<Dictionary<int, sbyte?>?, string?>
    {
        protected override string? Converter(Dictionary<int, sbyte?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<int, long>.Convert(item.Key), item => (object?)Conversion<sbyte?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfIntShort : Conversion<string?, Dictionary<int, short>?>
    {
        protected override Dictionary<int, short>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long>>()?.ToDictionary(item => Conversion<long, int>.Convert((long)item.Key), item => Conversion<long, short>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfIntShortToDictOfObjectObject : Conversion<Dictionary<int, short>?, string?>
    {
        protected override string? Converter(Dictionary<int, short>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<int, long>.Convert(item.Key), item => (object)Conversion<short, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfIntShortNullable : Conversion<string?, Dictionary<int, short?>?>
    {
        protected override Dictionary<int, short?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long?>>()?.ToDictionary(item => Conversion<long, int>.Convert((long)item.Key), item => Conversion<long?, short?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfIntShortNullableToDictOfObjectObject : Conversion<Dictionary<int, short?>?, string?>
    {
        protected override string? Converter(Dictionary<int, short?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<int, long>.Convert(item.Key), item => (object?)Conversion<short?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfIntInt : Conversion<string?, Dictionary<int, int>?>
    {
        protected override Dictionary<int, int>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long>>()?.ToDictionary(item => Conversion<long, int>.Convert((long)item.Key), item => Conversion<long, int>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfIntIntToDictOfObjectObject : Conversion<Dictionary<int, int>?, string?>
    {
        protected override string? Converter(Dictionary<int, int>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<int, long>.Convert(item.Key), item => (object)Conversion<int, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfIntIntNullable : Conversion<string?, Dictionary<int, int?>?>
    {
        protected override Dictionary<int, int?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long?>>()?.ToDictionary(item => Conversion<long, int>.Convert((long)item.Key), item => Conversion<long?, int?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfIntIntNullableToDictOfObjectObject : Conversion<Dictionary<int, int?>?, string?>
    {
        protected override string? Converter(Dictionary<int, int?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<int, long>.Convert(item.Key), item => (object?)Conversion<int?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfIntLong : Conversion<string?, Dictionary<int, long>?>
    {
        protected override Dictionary<int, long>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long>>()?.ToDictionary(item => Conversion<long, int>.Convert((long)item.Key), item => Conversion<long, long>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfIntLongToDictOfObjectObject : Conversion<Dictionary<int, long>?, string?>
    {
        protected override string? Converter(Dictionary<int, long>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<int, long>.Convert(item.Key), item => (object)Conversion<long, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfIntLongNullable : Conversion<string?, Dictionary<int, long?>?>
    {
        protected override Dictionary<int, long?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long?>>()?.ToDictionary(item => Conversion<long, int>.Convert((long)item.Key), item => Conversion<long?, long?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfIntLongNullableToDictOfObjectObject : Conversion<Dictionary<int, long?>?, string?>
    {
        protected override string? Converter(Dictionary<int, long?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<int, long>.Convert(item.Key), item => (object?)Conversion<long?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfIntFloat : Conversion<string?, Dictionary<int, float>?>
    {
        protected override Dictionary<int, float>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, double>>()?.ToDictionary(item => Conversion<long, int>.Convert((long)item.Key), item => Conversion<double, float>.Convert((double)item.Value)!);
        }
    }    
    internal class DictOfIntFloatToDictOfObjectObject : Conversion<Dictionary<int, float>?, string?>
    {
        protected override string? Converter(Dictionary<int, float>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<int, long>.Convert(item.Key), item => (object)Conversion<float, double>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfIntFloatNullable : Conversion<string?, Dictionary<int, float?>?>
    {
        protected override Dictionary<int, float?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, double?>>()?.ToDictionary(item => Conversion<long, int>.Convert((long)item.Key), item => Conversion<double?, float?>.Convert((double?)item.Value)!);
        }
    }    
    internal class DictOfIntFloatNullableToDictOfObjectObject : Conversion<Dictionary<int, float?>?, string?>
    {
        protected override string? Converter(Dictionary<int, float?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<int, long>.Convert(item.Key), item => (object?)Conversion<float?, double?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfIntDouble : Conversion<string?, Dictionary<int, double>?>
    {
        protected override Dictionary<int, double>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, double>>()?.ToDictionary(item => Conversion<long, int>.Convert((long)item.Key), item => Conversion<double, double>.Convert((double)item.Value)!);
        }
    }    
    internal class DictOfIntDoubleToDictOfObjectObject : Conversion<Dictionary<int, double>?, string?>
    {
        protected override string? Converter(Dictionary<int, double>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<int, long>.Convert(item.Key), item => (object)Conversion<double, double>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfIntDoubleNullable : Conversion<string?, Dictionary<int, double?>?>
    {
        protected override Dictionary<int, double?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, double?>>()?.ToDictionary(item => Conversion<long, int>.Convert((long)item.Key), item => Conversion<double?, double?>.Convert((double?)item.Value)!);
        }
    }    
    internal class DictOfIntDoubleNullableToDictOfObjectObject : Conversion<Dictionary<int, double?>?, string?>
    {
        protected override string? Converter(Dictionary<int, double?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<int, long>.Convert(item.Key), item => (object?)Conversion<double?, double?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfIntChar : Conversion<string?, Dictionary<int, char>?>
    {
        protected override Dictionary<int, char>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, string>>()?.ToDictionary(item => Conversion<long, int>.Convert((long)item.Key), item => Conversion<string, char>.Convert((string)item.Value)!);
        }
    }    
    internal class DictOfIntCharToDictOfObjectObject : Conversion<Dictionary<int, char>?, string?>
    {
        protected override string? Converter(Dictionary<int, char>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<int, long>.Convert(item.Key), item => (object)Conversion<char, string>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfIntCharNullable : Conversion<string?, Dictionary<int, char?>?>
    {
        protected override Dictionary<int, char?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, string>>()?.ToDictionary(item => Conversion<long, int>.Convert((long)item.Key), item => Conversion<string, char?>.Convert((string)item.Value));
        }
    }    
    internal class DictOfIntCharNullableToDictOfObjectObject : Conversion<Dictionary<int, char?>?, string?>
    {
        protected override string? Converter(Dictionary<int, char?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<int, long>.Convert(item.Key), item => (object?)Conversion<char?, string>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfIntString : Conversion<string?, Dictionary<int, string?>?>
    {
        protected override Dictionary<int, string?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, string>>()?.ToDictionary(item => Conversion<long, int>.Convert((long)item.Key), item => Conversion<string, string?>.Convert((string)item.Value));
        }
    }    
    internal class DictOfIntStringToDictOfObjectObject : Conversion<Dictionary<int, string?>?, string?>
    {
        protected override string? Converter(Dictionary<int, string?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<int, long>.Convert(item.Key), item => (object?)Conversion<string, string>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfIntDateTime : Conversion<string?, Dictionary<int, DateTime>?>
    {
        protected override Dictionary<int, DateTime>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long>>()?.ToDictionary(item => Conversion<long, int>.Convert((long)item.Key), item => Conversion<long, DateTime>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfIntDateTimeToDictOfObjectObject : Conversion<Dictionary<int, DateTime>?, string?>
    {
        protected override string? Converter(Dictionary<int, DateTime>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<int, long>.Convert(item.Key), item => (object)Conversion<DateTime, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfIntDateTimeNullable : Conversion<string?, Dictionary<int, DateTime?>?>
    {
        protected override Dictionary<int, DateTime?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long?>>()?.ToDictionary(item => Conversion<long, int>.Convert((long)item.Key), item => Conversion<long?, DateTime?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfIntDateTimeNullableToDictOfObjectObject : Conversion<Dictionary<int, DateTime?>?, string?>
    {
        protected override string? Converter(Dictionary<int, DateTime?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<int, long>.Convert(item.Key), item => (object?)Conversion<DateTime?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfIntGuid : Conversion<string?, Dictionary<int, Guid>?>
    {
        protected override Dictionary<int, Guid>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, string>>()?.ToDictionary(item => Conversion<long, int>.Convert((long)item.Key), item => Conversion<string, Guid>.Convert((string)item.Value)!);
        }
    }    
    internal class DictOfIntGuidToDictOfObjectObject : Conversion<Dictionary<int, Guid>?, string?>
    {
        protected override string? Converter(Dictionary<int, Guid>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<int, long>.Convert(item.Key), item => (object)Conversion<Guid, string>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfIntGuidNullable : Conversion<string?, Dictionary<int, Guid?>?>
    {
        protected override Dictionary<int, Guid?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, string>>()?.ToDictionary(item => Conversion<long, int>.Convert((long)item.Key), item => Conversion<string, Guid?>.Convert((string)item.Value));
        }
    }    
    internal class DictOfIntGuidNullableToDictOfObjectObject : Conversion<Dictionary<int, Guid?>?, string?>
    {
        protected override string? Converter(Dictionary<int, Guid?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<int, long>.Convert(item.Key), item => (object?)Conversion<Guid?, string>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfIntDecimal : Conversion<string?, Dictionary<int, decimal>?>
    {
        protected override Dictionary<int, decimal>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long>>()?.ToDictionary(item => Conversion<long, int>.Convert((long)item.Key), item => Conversion<long, decimal>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfIntDecimalToDictOfObjectObject : Conversion<Dictionary<int, decimal>?, string?>
    {
        protected override string? Converter(Dictionary<int, decimal>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<int, long>.Convert(item.Key), item => (object)Conversion<decimal, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfIntDecimalNullable : Conversion<string?, Dictionary<int, decimal?>?>
    {
        protected override Dictionary<int, decimal?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long?>>()?.ToDictionary(item => Conversion<long, int>.Convert((long)item.Key), item => Conversion<long?, decimal?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfIntDecimalNullableToDictOfObjectObject : Conversion<Dictionary<int, decimal?>?, string?>
    {
        protected override string? Converter(Dictionary<int, decimal?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<int, long>.Convert(item.Key), item => (object?)Conversion<decimal?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfIntCompressedString : Conversion<string?, Dictionary<int, CompressedString?>?>
    {
        protected override Dictionary<int, CompressedString?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, byte[]>>()?.ToDictionary(item => Conversion<long, int>.Convert((long)item.Key), item => Conversion<byte[], CompressedString?>.Convert((byte[])item.Value));
        }
    }    
    internal class DictOfIntCompressedStringToDictOfObjectObject : Conversion<Dictionary<int, CompressedString?>?, string?>
    {
        protected override string? Converter(Dictionary<int, CompressedString?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<int, long>.Convert(item.Key), item => (object?)Conversion<CompressedString, byte[]>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfLongBool : Conversion<string?, Dictionary<long, bool>?>
    {
        protected override Dictionary<long, bool>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, bool>>()?.ToDictionary(item => Conversion<long, long>.Convert((long)item.Key), item => Conversion<bool, bool>.Convert((bool)item.Value)!);
        }
    }    
    internal class DictOfLongBoolToDictOfObjectObject : Conversion<Dictionary<long, bool>?, string?>
    {
        protected override string? Converter(Dictionary<long, bool>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<long, long>.Convert(item.Key), item => (object)Conversion<bool, bool>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfLongBoolNullable : Conversion<string?, Dictionary<long, bool?>?>
    {
        protected override Dictionary<long, bool?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, bool?>>()?.ToDictionary(item => Conversion<long, long>.Convert((long)item.Key), item => Conversion<bool?, bool?>.Convert((bool?)item.Value)!);
        }
    }    
    internal class DictOfLongBoolNullableToDictOfObjectObject : Conversion<Dictionary<long, bool?>?, string?>
    {
        protected override string? Converter(Dictionary<long, bool?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<long, long>.Convert(item.Key), item => (object?)Conversion<bool?, bool?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfLongSbyte : Conversion<string?, Dictionary<long, sbyte>?>
    {
        protected override Dictionary<long, sbyte>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long>>()?.ToDictionary(item => Conversion<long, long>.Convert((long)item.Key), item => Conversion<long, sbyte>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfLongSbyteToDictOfObjectObject : Conversion<Dictionary<long, sbyte>?, string?>
    {
        protected override string? Converter(Dictionary<long, sbyte>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<long, long>.Convert(item.Key), item => (object)Conversion<sbyte, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfLongSbyteNullable : Conversion<string?, Dictionary<long, sbyte?>?>
    {
        protected override Dictionary<long, sbyte?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long?>>()?.ToDictionary(item => Conversion<long, long>.Convert((long)item.Key), item => Conversion<long?, sbyte?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfLongSbyteNullableToDictOfObjectObject : Conversion<Dictionary<long, sbyte?>?, string?>
    {
        protected override string? Converter(Dictionary<long, sbyte?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<long, long>.Convert(item.Key), item => (object?)Conversion<sbyte?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfLongShort : Conversion<string?, Dictionary<long, short>?>
    {
        protected override Dictionary<long, short>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long>>()?.ToDictionary(item => Conversion<long, long>.Convert((long)item.Key), item => Conversion<long, short>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfLongShortToDictOfObjectObject : Conversion<Dictionary<long, short>?, string?>
    {
        protected override string? Converter(Dictionary<long, short>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<long, long>.Convert(item.Key), item => (object)Conversion<short, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfLongShortNullable : Conversion<string?, Dictionary<long, short?>?>
    {
        protected override Dictionary<long, short?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long?>>()?.ToDictionary(item => Conversion<long, long>.Convert((long)item.Key), item => Conversion<long?, short?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfLongShortNullableToDictOfObjectObject : Conversion<Dictionary<long, short?>?, string?>
    {
        protected override string? Converter(Dictionary<long, short?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<long, long>.Convert(item.Key), item => (object?)Conversion<short?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfLongInt : Conversion<string?, Dictionary<long, int>?>
    {
        protected override Dictionary<long, int>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long>>()?.ToDictionary(item => Conversion<long, long>.Convert((long)item.Key), item => Conversion<long, int>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfLongIntToDictOfObjectObject : Conversion<Dictionary<long, int>?, string?>
    {
        protected override string? Converter(Dictionary<long, int>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<long, long>.Convert(item.Key), item => (object)Conversion<int, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfLongIntNullable : Conversion<string?, Dictionary<long, int?>?>
    {
        protected override Dictionary<long, int?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long?>>()?.ToDictionary(item => Conversion<long, long>.Convert((long)item.Key), item => Conversion<long?, int?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfLongIntNullableToDictOfObjectObject : Conversion<Dictionary<long, int?>?, string?>
    {
        protected override string? Converter(Dictionary<long, int?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<long, long>.Convert(item.Key), item => (object?)Conversion<int?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfLongLong : Conversion<string?, Dictionary<long, long>?>
    {
        protected override Dictionary<long, long>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long>>()?.ToDictionary(item => Conversion<long, long>.Convert((long)item.Key), item => Conversion<long, long>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfLongLongToDictOfObjectObject : Conversion<Dictionary<long, long>?, string?>
    {
        protected override string? Converter(Dictionary<long, long>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<long, long>.Convert(item.Key), item => (object)Conversion<long, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfLongLongNullable : Conversion<string?, Dictionary<long, long?>?>
    {
        protected override Dictionary<long, long?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long?>>()?.ToDictionary(item => Conversion<long, long>.Convert((long)item.Key), item => Conversion<long?, long?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfLongLongNullableToDictOfObjectObject : Conversion<Dictionary<long, long?>?, string?>
    {
        protected override string? Converter(Dictionary<long, long?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<long, long>.Convert(item.Key), item => (object?)Conversion<long?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfLongFloat : Conversion<string?, Dictionary<long, float>?>
    {
        protected override Dictionary<long, float>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, double>>()?.ToDictionary(item => Conversion<long, long>.Convert((long)item.Key), item => Conversion<double, float>.Convert((double)item.Value)!);
        }
    }    
    internal class DictOfLongFloatToDictOfObjectObject : Conversion<Dictionary<long, float>?, string?>
    {
        protected override string? Converter(Dictionary<long, float>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<long, long>.Convert(item.Key), item => (object)Conversion<float, double>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfLongFloatNullable : Conversion<string?, Dictionary<long, float?>?>
    {
        protected override Dictionary<long, float?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, double?>>()?.ToDictionary(item => Conversion<long, long>.Convert((long)item.Key), item => Conversion<double?, float?>.Convert((double?)item.Value)!);
        }
    }    
    internal class DictOfLongFloatNullableToDictOfObjectObject : Conversion<Dictionary<long, float?>?, string?>
    {
        protected override string? Converter(Dictionary<long, float?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<long, long>.Convert(item.Key), item => (object?)Conversion<float?, double?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfLongDouble : Conversion<string?, Dictionary<long, double>?>
    {
        protected override Dictionary<long, double>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, double>>()?.ToDictionary(item => Conversion<long, long>.Convert((long)item.Key), item => Conversion<double, double>.Convert((double)item.Value)!);
        }
    }    
    internal class DictOfLongDoubleToDictOfObjectObject : Conversion<Dictionary<long, double>?, string?>
    {
        protected override string? Converter(Dictionary<long, double>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<long, long>.Convert(item.Key), item => (object)Conversion<double, double>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfLongDoubleNullable : Conversion<string?, Dictionary<long, double?>?>
    {
        protected override Dictionary<long, double?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, double?>>()?.ToDictionary(item => Conversion<long, long>.Convert((long)item.Key), item => Conversion<double?, double?>.Convert((double?)item.Value)!);
        }
    }    
    internal class DictOfLongDoubleNullableToDictOfObjectObject : Conversion<Dictionary<long, double?>?, string?>
    {
        protected override string? Converter(Dictionary<long, double?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<long, long>.Convert(item.Key), item => (object?)Conversion<double?, double?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfLongChar : Conversion<string?, Dictionary<long, char>?>
    {
        protected override Dictionary<long, char>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, string>>()?.ToDictionary(item => Conversion<long, long>.Convert((long)item.Key), item => Conversion<string, char>.Convert((string)item.Value)!);
        }
    }    
    internal class DictOfLongCharToDictOfObjectObject : Conversion<Dictionary<long, char>?, string?>
    {
        protected override string? Converter(Dictionary<long, char>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<long, long>.Convert(item.Key), item => (object)Conversion<char, string>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfLongCharNullable : Conversion<string?, Dictionary<long, char?>?>
    {
        protected override Dictionary<long, char?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, string>>()?.ToDictionary(item => Conversion<long, long>.Convert((long)item.Key), item => Conversion<string, char?>.Convert((string)item.Value));
        }
    }    
    internal class DictOfLongCharNullableToDictOfObjectObject : Conversion<Dictionary<long, char?>?, string?>
    {
        protected override string? Converter(Dictionary<long, char?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<long, long>.Convert(item.Key), item => (object?)Conversion<char?, string>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfLongString : Conversion<string?, Dictionary<long, string?>?>
    {
        protected override Dictionary<long, string?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, string>>()?.ToDictionary(item => Conversion<long, long>.Convert((long)item.Key), item => Conversion<string, string?>.Convert((string)item.Value));
        }
    }    
    internal class DictOfLongStringToDictOfObjectObject : Conversion<Dictionary<long, string?>?, string?>
    {
        protected override string? Converter(Dictionary<long, string?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<long, long>.Convert(item.Key), item => (object?)Conversion<string, string>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfLongDateTime : Conversion<string?, Dictionary<long, DateTime>?>
    {
        protected override Dictionary<long, DateTime>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long>>()?.ToDictionary(item => Conversion<long, long>.Convert((long)item.Key), item => Conversion<long, DateTime>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfLongDateTimeToDictOfObjectObject : Conversion<Dictionary<long, DateTime>?, string?>
    {
        protected override string? Converter(Dictionary<long, DateTime>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<long, long>.Convert(item.Key), item => (object)Conversion<DateTime, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfLongDateTimeNullable : Conversion<string?, Dictionary<long, DateTime?>?>
    {
        protected override Dictionary<long, DateTime?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long?>>()?.ToDictionary(item => Conversion<long, long>.Convert((long)item.Key), item => Conversion<long?, DateTime?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfLongDateTimeNullableToDictOfObjectObject : Conversion<Dictionary<long, DateTime?>?, string?>
    {
        protected override string? Converter(Dictionary<long, DateTime?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<long, long>.Convert(item.Key), item => (object?)Conversion<DateTime?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfLongGuid : Conversion<string?, Dictionary<long, Guid>?>
    {
        protected override Dictionary<long, Guid>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, string>>()?.ToDictionary(item => Conversion<long, long>.Convert((long)item.Key), item => Conversion<string, Guid>.Convert((string)item.Value)!);
        }
    }    
    internal class DictOfLongGuidToDictOfObjectObject : Conversion<Dictionary<long, Guid>?, string?>
    {
        protected override string? Converter(Dictionary<long, Guid>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<long, long>.Convert(item.Key), item => (object)Conversion<Guid, string>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfLongGuidNullable : Conversion<string?, Dictionary<long, Guid?>?>
    {
        protected override Dictionary<long, Guid?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, string>>()?.ToDictionary(item => Conversion<long, long>.Convert((long)item.Key), item => Conversion<string, Guid?>.Convert((string)item.Value));
        }
    }    
    internal class DictOfLongGuidNullableToDictOfObjectObject : Conversion<Dictionary<long, Guid?>?, string?>
    {
        protected override string? Converter(Dictionary<long, Guid?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<long, long>.Convert(item.Key), item => (object?)Conversion<Guid?, string>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfLongDecimal : Conversion<string?, Dictionary<long, decimal>?>
    {
        protected override Dictionary<long, decimal>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long>>()?.ToDictionary(item => Conversion<long, long>.Convert((long)item.Key), item => Conversion<long, decimal>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfLongDecimalToDictOfObjectObject : Conversion<Dictionary<long, decimal>?, string?>
    {
        protected override string? Converter(Dictionary<long, decimal>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<long, long>.Convert(item.Key), item => (object)Conversion<decimal, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfLongDecimalNullable : Conversion<string?, Dictionary<long, decimal?>?>
    {
        protected override Dictionary<long, decimal?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long?>>()?.ToDictionary(item => Conversion<long, long>.Convert((long)item.Key), item => Conversion<long?, decimal?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfLongDecimalNullableToDictOfObjectObject : Conversion<Dictionary<long, decimal?>?, string?>
    {
        protected override string? Converter(Dictionary<long, decimal?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<long, long>.Convert(item.Key), item => (object?)Conversion<decimal?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfLongCompressedString : Conversion<string?, Dictionary<long, CompressedString?>?>
    {
        protected override Dictionary<long, CompressedString?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, byte[]>>()?.ToDictionary(item => Conversion<long, long>.Convert((long)item.Key), item => Conversion<byte[], CompressedString?>.Convert((byte[])item.Value));
        }
    }    
    internal class DictOfLongCompressedStringToDictOfObjectObject : Conversion<Dictionary<long, CompressedString?>?, string?>
    {
        protected override string? Converter(Dictionary<long, CompressedString?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<long, long>.Convert(item.Key), item => (object?)Conversion<CompressedString, byte[]>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfFloatBool : Conversion<string?, Dictionary<float, bool>?>
    {
        protected override Dictionary<float, bool>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<double, bool>>()?.ToDictionary(item => Conversion<double, float>.Convert((double)item.Key), item => Conversion<bool, bool>.Convert((bool)item.Value)!);
        }
    }    
    internal class DictOfFloatBoolToDictOfObjectObject : Conversion<Dictionary<float, bool>?, string?>
    {
        protected override string? Converter(Dictionary<float, bool>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<float, double>.Convert(item.Key), item => (object)Conversion<bool, bool>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfFloatBoolNullable : Conversion<string?, Dictionary<float, bool?>?>
    {
        protected override Dictionary<float, bool?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<double, bool?>>()?.ToDictionary(item => Conversion<double, float>.Convert((double)item.Key), item => Conversion<bool?, bool?>.Convert((bool?)item.Value)!);
        }
    }    
    internal class DictOfFloatBoolNullableToDictOfObjectObject : Conversion<Dictionary<float, bool?>?, string?>
    {
        protected override string? Converter(Dictionary<float, bool?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<float, double>.Convert(item.Key), item => (object?)Conversion<bool?, bool?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfFloatSbyte : Conversion<string?, Dictionary<float, sbyte>?>
    {
        protected override Dictionary<float, sbyte>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<double, long>>()?.ToDictionary(item => Conversion<double, float>.Convert((double)item.Key), item => Conversion<long, sbyte>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfFloatSbyteToDictOfObjectObject : Conversion<Dictionary<float, sbyte>?, string?>
    {
        protected override string? Converter(Dictionary<float, sbyte>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<float, double>.Convert(item.Key), item => (object)Conversion<sbyte, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfFloatSbyteNullable : Conversion<string?, Dictionary<float, sbyte?>?>
    {
        protected override Dictionary<float, sbyte?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<double, long?>>()?.ToDictionary(item => Conversion<double, float>.Convert((double)item.Key), item => Conversion<long?, sbyte?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfFloatSbyteNullableToDictOfObjectObject : Conversion<Dictionary<float, sbyte?>?, string?>
    {
        protected override string? Converter(Dictionary<float, sbyte?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<float, double>.Convert(item.Key), item => (object?)Conversion<sbyte?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfFloatShort : Conversion<string?, Dictionary<float, short>?>
    {
        protected override Dictionary<float, short>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<double, long>>()?.ToDictionary(item => Conversion<double, float>.Convert((double)item.Key), item => Conversion<long, short>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfFloatShortToDictOfObjectObject : Conversion<Dictionary<float, short>?, string?>
    {
        protected override string? Converter(Dictionary<float, short>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<float, double>.Convert(item.Key), item => (object)Conversion<short, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfFloatShortNullable : Conversion<string?, Dictionary<float, short?>?>
    {
        protected override Dictionary<float, short?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<double, long?>>()?.ToDictionary(item => Conversion<double, float>.Convert((double)item.Key), item => Conversion<long?, short?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfFloatShortNullableToDictOfObjectObject : Conversion<Dictionary<float, short?>?, string?>
    {
        protected override string? Converter(Dictionary<float, short?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<float, double>.Convert(item.Key), item => (object?)Conversion<short?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfFloatInt : Conversion<string?, Dictionary<float, int>?>
    {
        protected override Dictionary<float, int>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<double, long>>()?.ToDictionary(item => Conversion<double, float>.Convert((double)item.Key), item => Conversion<long, int>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfFloatIntToDictOfObjectObject : Conversion<Dictionary<float, int>?, string?>
    {
        protected override string? Converter(Dictionary<float, int>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<float, double>.Convert(item.Key), item => (object)Conversion<int, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfFloatIntNullable : Conversion<string?, Dictionary<float, int?>?>
    {
        protected override Dictionary<float, int?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<double, long?>>()?.ToDictionary(item => Conversion<double, float>.Convert((double)item.Key), item => Conversion<long?, int?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfFloatIntNullableToDictOfObjectObject : Conversion<Dictionary<float, int?>?, string?>
    {
        protected override string? Converter(Dictionary<float, int?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<float, double>.Convert(item.Key), item => (object?)Conversion<int?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfFloatLong : Conversion<string?, Dictionary<float, long>?>
    {
        protected override Dictionary<float, long>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<double, long>>()?.ToDictionary(item => Conversion<double, float>.Convert((double)item.Key), item => Conversion<long, long>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfFloatLongToDictOfObjectObject : Conversion<Dictionary<float, long>?, string?>
    {
        protected override string? Converter(Dictionary<float, long>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<float, double>.Convert(item.Key), item => (object)Conversion<long, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfFloatLongNullable : Conversion<string?, Dictionary<float, long?>?>
    {
        protected override Dictionary<float, long?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<double, long?>>()?.ToDictionary(item => Conversion<double, float>.Convert((double)item.Key), item => Conversion<long?, long?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfFloatLongNullableToDictOfObjectObject : Conversion<Dictionary<float, long?>?, string?>
    {
        protected override string? Converter(Dictionary<float, long?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<float, double>.Convert(item.Key), item => (object?)Conversion<long?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfFloatFloat : Conversion<string?, Dictionary<float, float>?>
    {
        protected override Dictionary<float, float>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<double, double>>()?.ToDictionary(item => Conversion<double, float>.Convert((double)item.Key), item => Conversion<double, float>.Convert((double)item.Value)!);
        }
    }    
    internal class DictOfFloatFloatToDictOfObjectObject : Conversion<Dictionary<float, float>?, string?>
    {
        protected override string? Converter(Dictionary<float, float>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<float, double>.Convert(item.Key), item => (object)Conversion<float, double>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfFloatFloatNullable : Conversion<string?, Dictionary<float, float?>?>
    {
        protected override Dictionary<float, float?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<double, double?>>()?.ToDictionary(item => Conversion<double, float>.Convert((double)item.Key), item => Conversion<double?, float?>.Convert((double?)item.Value)!);
        }
    }    
    internal class DictOfFloatFloatNullableToDictOfObjectObject : Conversion<Dictionary<float, float?>?, string?>
    {
        protected override string? Converter(Dictionary<float, float?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<float, double>.Convert(item.Key), item => (object?)Conversion<float?, double?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfFloatDouble : Conversion<string?, Dictionary<float, double>?>
    {
        protected override Dictionary<float, double>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<double, double>>()?.ToDictionary(item => Conversion<double, float>.Convert((double)item.Key), item => Conversion<double, double>.Convert((double)item.Value)!);
        }
    }    
    internal class DictOfFloatDoubleToDictOfObjectObject : Conversion<Dictionary<float, double>?, string?>
    {
        protected override string? Converter(Dictionary<float, double>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<float, double>.Convert(item.Key), item => (object)Conversion<double, double>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfFloatDoubleNullable : Conversion<string?, Dictionary<float, double?>?>
    {
        protected override Dictionary<float, double?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<double, double?>>()?.ToDictionary(item => Conversion<double, float>.Convert((double)item.Key), item => Conversion<double?, double?>.Convert((double?)item.Value)!);
        }
    }    
    internal class DictOfFloatDoubleNullableToDictOfObjectObject : Conversion<Dictionary<float, double?>?, string?>
    {
        protected override string? Converter(Dictionary<float, double?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<float, double>.Convert(item.Key), item => (object?)Conversion<double?, double?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfFloatChar : Conversion<string?, Dictionary<float, char>?>
    {
        protected override Dictionary<float, char>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<double, string>>()?.ToDictionary(item => Conversion<double, float>.Convert((double)item.Key), item => Conversion<string, char>.Convert((string)item.Value)!);
        }
    }    
    internal class DictOfFloatCharToDictOfObjectObject : Conversion<Dictionary<float, char>?, string?>
    {
        protected override string? Converter(Dictionary<float, char>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<float, double>.Convert(item.Key), item => (object)Conversion<char, string>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfFloatCharNullable : Conversion<string?, Dictionary<float, char?>?>
    {
        protected override Dictionary<float, char?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<double, string>>()?.ToDictionary(item => Conversion<double, float>.Convert((double)item.Key), item => Conversion<string, char?>.Convert((string)item.Value));
        }
    }    
    internal class DictOfFloatCharNullableToDictOfObjectObject : Conversion<Dictionary<float, char?>?, string?>
    {
        protected override string? Converter(Dictionary<float, char?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<float, double>.Convert(item.Key), item => (object?)Conversion<char?, string>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfFloatString : Conversion<string?, Dictionary<float, string?>?>
    {
        protected override Dictionary<float, string?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<double, string>>()?.ToDictionary(item => Conversion<double, float>.Convert((double)item.Key), item => Conversion<string, string?>.Convert((string)item.Value));
        }
    }    
    internal class DictOfFloatStringToDictOfObjectObject : Conversion<Dictionary<float, string?>?, string?>
    {
        protected override string? Converter(Dictionary<float, string?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<float, double>.Convert(item.Key), item => (object?)Conversion<string, string>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfFloatDateTime : Conversion<string?, Dictionary<float, DateTime>?>
    {
        protected override Dictionary<float, DateTime>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<double, long>>()?.ToDictionary(item => Conversion<double, float>.Convert((double)item.Key), item => Conversion<long, DateTime>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfFloatDateTimeToDictOfObjectObject : Conversion<Dictionary<float, DateTime>?, string?>
    {
        protected override string? Converter(Dictionary<float, DateTime>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<float, double>.Convert(item.Key), item => (object)Conversion<DateTime, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfFloatDateTimeNullable : Conversion<string?, Dictionary<float, DateTime?>?>
    {
        protected override Dictionary<float, DateTime?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<double, long?>>()?.ToDictionary(item => Conversion<double, float>.Convert((double)item.Key), item => Conversion<long?, DateTime?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfFloatDateTimeNullableToDictOfObjectObject : Conversion<Dictionary<float, DateTime?>?, string?>
    {
        protected override string? Converter(Dictionary<float, DateTime?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<float, double>.Convert(item.Key), item => (object?)Conversion<DateTime?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfFloatGuid : Conversion<string?, Dictionary<float, Guid>?>
    {
        protected override Dictionary<float, Guid>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<double, string>>()?.ToDictionary(item => Conversion<double, float>.Convert((double)item.Key), item => Conversion<string, Guid>.Convert((string)item.Value)!);
        }
    }    
    internal class DictOfFloatGuidToDictOfObjectObject : Conversion<Dictionary<float, Guid>?, string?>
    {
        protected override string? Converter(Dictionary<float, Guid>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<float, double>.Convert(item.Key), item => (object)Conversion<Guid, string>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfFloatGuidNullable : Conversion<string?, Dictionary<float, Guid?>?>
    {
        protected override Dictionary<float, Guid?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<double, string>>()?.ToDictionary(item => Conversion<double, float>.Convert((double)item.Key), item => Conversion<string, Guid?>.Convert((string)item.Value));
        }
    }    
    internal class DictOfFloatGuidNullableToDictOfObjectObject : Conversion<Dictionary<float, Guid?>?, string?>
    {
        protected override string? Converter(Dictionary<float, Guid?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<float, double>.Convert(item.Key), item => (object?)Conversion<Guid?, string>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfFloatDecimal : Conversion<string?, Dictionary<float, decimal>?>
    {
        protected override Dictionary<float, decimal>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<double, long>>()?.ToDictionary(item => Conversion<double, float>.Convert((double)item.Key), item => Conversion<long, decimal>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfFloatDecimalToDictOfObjectObject : Conversion<Dictionary<float, decimal>?, string?>
    {
        protected override string? Converter(Dictionary<float, decimal>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<float, double>.Convert(item.Key), item => (object)Conversion<decimal, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfFloatDecimalNullable : Conversion<string?, Dictionary<float, decimal?>?>
    {
        protected override Dictionary<float, decimal?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<double, long?>>()?.ToDictionary(item => Conversion<double, float>.Convert((double)item.Key), item => Conversion<long?, decimal?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfFloatDecimalNullableToDictOfObjectObject : Conversion<Dictionary<float, decimal?>?, string?>
    {
        protected override string? Converter(Dictionary<float, decimal?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<float, double>.Convert(item.Key), item => (object?)Conversion<decimal?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfFloatCompressedString : Conversion<string?, Dictionary<float, CompressedString?>?>
    {
        protected override Dictionary<float, CompressedString?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<double, byte[]>>()?.ToDictionary(item => Conversion<double, float>.Convert((double)item.Key), item => Conversion<byte[], CompressedString?>.Convert((byte[])item.Value));
        }
    }    
    internal class DictOfFloatCompressedStringToDictOfObjectObject : Conversion<Dictionary<float, CompressedString?>?, string?>
    {
        protected override string? Converter(Dictionary<float, CompressedString?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<float, double>.Convert(item.Key), item => (object?)Conversion<CompressedString, byte[]>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDoubleBool : Conversion<string?, Dictionary<double, bool>?>
    {
        protected override Dictionary<double, bool>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<double, bool>>()?.ToDictionary(item => Conversion<double, double>.Convert((double)item.Key), item => Conversion<bool, bool>.Convert((bool)item.Value)!);
        }
    }    
    internal class DictOfDoubleBoolToDictOfObjectObject : Conversion<Dictionary<double, bool>?, string?>
    {
        protected override string? Converter(Dictionary<double, bool>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<double, double>.Convert(item.Key), item => (object)Conversion<bool, bool>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDoubleBoolNullable : Conversion<string?, Dictionary<double, bool?>?>
    {
        protected override Dictionary<double, bool?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<double, bool?>>()?.ToDictionary(item => Conversion<double, double>.Convert((double)item.Key), item => Conversion<bool?, bool?>.Convert((bool?)item.Value)!);
        }
    }    
    internal class DictOfDoubleBoolNullableToDictOfObjectObject : Conversion<Dictionary<double, bool?>?, string?>
    {
        protected override string? Converter(Dictionary<double, bool?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<double, double>.Convert(item.Key), item => (object?)Conversion<bool?, bool?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDoubleSbyte : Conversion<string?, Dictionary<double, sbyte>?>
    {
        protected override Dictionary<double, sbyte>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<double, long>>()?.ToDictionary(item => Conversion<double, double>.Convert((double)item.Key), item => Conversion<long, sbyte>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfDoubleSbyteToDictOfObjectObject : Conversion<Dictionary<double, sbyte>?, string?>
    {
        protected override string? Converter(Dictionary<double, sbyte>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<double, double>.Convert(item.Key), item => (object)Conversion<sbyte, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDoubleSbyteNullable : Conversion<string?, Dictionary<double, sbyte?>?>
    {
        protected override Dictionary<double, sbyte?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<double, long?>>()?.ToDictionary(item => Conversion<double, double>.Convert((double)item.Key), item => Conversion<long?, sbyte?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfDoubleSbyteNullableToDictOfObjectObject : Conversion<Dictionary<double, sbyte?>?, string?>
    {
        protected override string? Converter(Dictionary<double, sbyte?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<double, double>.Convert(item.Key), item => (object?)Conversion<sbyte?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDoubleShort : Conversion<string?, Dictionary<double, short>?>
    {
        protected override Dictionary<double, short>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<double, long>>()?.ToDictionary(item => Conversion<double, double>.Convert((double)item.Key), item => Conversion<long, short>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfDoubleShortToDictOfObjectObject : Conversion<Dictionary<double, short>?, string?>
    {
        protected override string? Converter(Dictionary<double, short>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<double, double>.Convert(item.Key), item => (object)Conversion<short, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDoubleShortNullable : Conversion<string?, Dictionary<double, short?>?>
    {
        protected override Dictionary<double, short?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<double, long?>>()?.ToDictionary(item => Conversion<double, double>.Convert((double)item.Key), item => Conversion<long?, short?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfDoubleShortNullableToDictOfObjectObject : Conversion<Dictionary<double, short?>?, string?>
    {
        protected override string? Converter(Dictionary<double, short?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<double, double>.Convert(item.Key), item => (object?)Conversion<short?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDoubleInt : Conversion<string?, Dictionary<double, int>?>
    {
        protected override Dictionary<double, int>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<double, long>>()?.ToDictionary(item => Conversion<double, double>.Convert((double)item.Key), item => Conversion<long, int>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfDoubleIntToDictOfObjectObject : Conversion<Dictionary<double, int>?, string?>
    {
        protected override string? Converter(Dictionary<double, int>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<double, double>.Convert(item.Key), item => (object)Conversion<int, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDoubleIntNullable : Conversion<string?, Dictionary<double, int?>?>
    {
        protected override Dictionary<double, int?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<double, long?>>()?.ToDictionary(item => Conversion<double, double>.Convert((double)item.Key), item => Conversion<long?, int?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfDoubleIntNullableToDictOfObjectObject : Conversion<Dictionary<double, int?>?, string?>
    {
        protected override string? Converter(Dictionary<double, int?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<double, double>.Convert(item.Key), item => (object?)Conversion<int?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDoubleLong : Conversion<string?, Dictionary<double, long>?>
    {
        protected override Dictionary<double, long>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<double, long>>()?.ToDictionary(item => Conversion<double, double>.Convert((double)item.Key), item => Conversion<long, long>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfDoubleLongToDictOfObjectObject : Conversion<Dictionary<double, long>?, string?>
    {
        protected override string? Converter(Dictionary<double, long>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<double, double>.Convert(item.Key), item => (object)Conversion<long, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDoubleLongNullable : Conversion<string?, Dictionary<double, long?>?>
    {
        protected override Dictionary<double, long?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<double, long?>>()?.ToDictionary(item => Conversion<double, double>.Convert((double)item.Key), item => Conversion<long?, long?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfDoubleLongNullableToDictOfObjectObject : Conversion<Dictionary<double, long?>?, string?>
    {
        protected override string? Converter(Dictionary<double, long?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<double, double>.Convert(item.Key), item => (object?)Conversion<long?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDoubleFloat : Conversion<string?, Dictionary<double, float>?>
    {
        protected override Dictionary<double, float>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<double, double>>()?.ToDictionary(item => Conversion<double, double>.Convert((double)item.Key), item => Conversion<double, float>.Convert((double)item.Value)!);
        }
    }    
    internal class DictOfDoubleFloatToDictOfObjectObject : Conversion<Dictionary<double, float>?, string?>
    {
        protected override string? Converter(Dictionary<double, float>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<double, double>.Convert(item.Key), item => (object)Conversion<float, double>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDoubleFloatNullable : Conversion<string?, Dictionary<double, float?>?>
    {
        protected override Dictionary<double, float?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<double, double?>>()?.ToDictionary(item => Conversion<double, double>.Convert((double)item.Key), item => Conversion<double?, float?>.Convert((double?)item.Value)!);
        }
    }    
    internal class DictOfDoubleFloatNullableToDictOfObjectObject : Conversion<Dictionary<double, float?>?, string?>
    {
        protected override string? Converter(Dictionary<double, float?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<double, double>.Convert(item.Key), item => (object?)Conversion<float?, double?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDoubleDouble : Conversion<string?, Dictionary<double, double>?>
    {
        protected override Dictionary<double, double>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<double, double>>()?.ToDictionary(item => Conversion<double, double>.Convert((double)item.Key), item => Conversion<double, double>.Convert((double)item.Value)!);
        }
    }    
    internal class DictOfDoubleDoubleToDictOfObjectObject : Conversion<Dictionary<double, double>?, string?>
    {
        protected override string? Converter(Dictionary<double, double>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<double, double>.Convert(item.Key), item => (object)Conversion<double, double>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDoubleDoubleNullable : Conversion<string?, Dictionary<double, double?>?>
    {
        protected override Dictionary<double, double?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<double, double?>>()?.ToDictionary(item => Conversion<double, double>.Convert((double)item.Key), item => Conversion<double?, double?>.Convert((double?)item.Value)!);
        }
    }    
    internal class DictOfDoubleDoubleNullableToDictOfObjectObject : Conversion<Dictionary<double, double?>?, string?>
    {
        protected override string? Converter(Dictionary<double, double?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<double, double>.Convert(item.Key), item => (object?)Conversion<double?, double?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDoubleChar : Conversion<string?, Dictionary<double, char>?>
    {
        protected override Dictionary<double, char>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<double, string>>()?.ToDictionary(item => Conversion<double, double>.Convert((double)item.Key), item => Conversion<string, char>.Convert((string)item.Value)!);
        }
    }    
    internal class DictOfDoubleCharToDictOfObjectObject : Conversion<Dictionary<double, char>?, string?>
    {
        protected override string? Converter(Dictionary<double, char>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<double, double>.Convert(item.Key), item => (object)Conversion<char, string>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDoubleCharNullable : Conversion<string?, Dictionary<double, char?>?>
    {
        protected override Dictionary<double, char?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<double, string>>()?.ToDictionary(item => Conversion<double, double>.Convert((double)item.Key), item => Conversion<string, char?>.Convert((string)item.Value));
        }
    }    
    internal class DictOfDoubleCharNullableToDictOfObjectObject : Conversion<Dictionary<double, char?>?, string?>
    {
        protected override string? Converter(Dictionary<double, char?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<double, double>.Convert(item.Key), item => (object?)Conversion<char?, string>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDoubleString : Conversion<string?, Dictionary<double, string?>?>
    {
        protected override Dictionary<double, string?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<double, string>>()?.ToDictionary(item => Conversion<double, double>.Convert((double)item.Key), item => Conversion<string, string?>.Convert((string)item.Value));
        }
    }    
    internal class DictOfDoubleStringToDictOfObjectObject : Conversion<Dictionary<double, string?>?, string?>
    {
        protected override string? Converter(Dictionary<double, string?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<double, double>.Convert(item.Key), item => (object?)Conversion<string, string>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDoubleDateTime : Conversion<string?, Dictionary<double, DateTime>?>
    {
        protected override Dictionary<double, DateTime>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<double, long>>()?.ToDictionary(item => Conversion<double, double>.Convert((double)item.Key), item => Conversion<long, DateTime>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfDoubleDateTimeToDictOfObjectObject : Conversion<Dictionary<double, DateTime>?, string?>
    {
        protected override string? Converter(Dictionary<double, DateTime>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<double, double>.Convert(item.Key), item => (object)Conversion<DateTime, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDoubleDateTimeNullable : Conversion<string?, Dictionary<double, DateTime?>?>
    {
        protected override Dictionary<double, DateTime?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<double, long?>>()?.ToDictionary(item => Conversion<double, double>.Convert((double)item.Key), item => Conversion<long?, DateTime?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfDoubleDateTimeNullableToDictOfObjectObject : Conversion<Dictionary<double, DateTime?>?, string?>
    {
        protected override string? Converter(Dictionary<double, DateTime?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<double, double>.Convert(item.Key), item => (object?)Conversion<DateTime?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDoubleGuid : Conversion<string?, Dictionary<double, Guid>?>
    {
        protected override Dictionary<double, Guid>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<double, string>>()?.ToDictionary(item => Conversion<double, double>.Convert((double)item.Key), item => Conversion<string, Guid>.Convert((string)item.Value)!);
        }
    }    
    internal class DictOfDoubleGuidToDictOfObjectObject : Conversion<Dictionary<double, Guid>?, string?>
    {
        protected override string? Converter(Dictionary<double, Guid>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<double, double>.Convert(item.Key), item => (object)Conversion<Guid, string>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDoubleGuidNullable : Conversion<string?, Dictionary<double, Guid?>?>
    {
        protected override Dictionary<double, Guid?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<double, string>>()?.ToDictionary(item => Conversion<double, double>.Convert((double)item.Key), item => Conversion<string, Guid?>.Convert((string)item.Value));
        }
    }    
    internal class DictOfDoubleGuidNullableToDictOfObjectObject : Conversion<Dictionary<double, Guid?>?, string?>
    {
        protected override string? Converter(Dictionary<double, Guid?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<double, double>.Convert(item.Key), item => (object?)Conversion<Guid?, string>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDoubleDecimal : Conversion<string?, Dictionary<double, decimal>?>
    {
        protected override Dictionary<double, decimal>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<double, long>>()?.ToDictionary(item => Conversion<double, double>.Convert((double)item.Key), item => Conversion<long, decimal>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfDoubleDecimalToDictOfObjectObject : Conversion<Dictionary<double, decimal>?, string?>
    {
        protected override string? Converter(Dictionary<double, decimal>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<double, double>.Convert(item.Key), item => (object)Conversion<decimal, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDoubleDecimalNullable : Conversion<string?, Dictionary<double, decimal?>?>
    {
        protected override Dictionary<double, decimal?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<double, long?>>()?.ToDictionary(item => Conversion<double, double>.Convert((double)item.Key), item => Conversion<long?, decimal?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfDoubleDecimalNullableToDictOfObjectObject : Conversion<Dictionary<double, decimal?>?, string?>
    {
        protected override string? Converter(Dictionary<double, decimal?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<double, double>.Convert(item.Key), item => (object?)Conversion<decimal?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDoubleCompressedString : Conversion<string?, Dictionary<double, CompressedString?>?>
    {
        protected override Dictionary<double, CompressedString?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<double, byte[]>>()?.ToDictionary(item => Conversion<double, double>.Convert((double)item.Key), item => Conversion<byte[], CompressedString?>.Convert((byte[])item.Value));
        }
    }    
    internal class DictOfDoubleCompressedStringToDictOfObjectObject : Conversion<Dictionary<double, CompressedString?>?, string?>
    {
        protected override string? Converter(Dictionary<double, CompressedString?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<double, double>.Convert(item.Key), item => (object?)Conversion<CompressedString, byte[]>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfCharBool : Conversion<string?, Dictionary<char, bool>?>
    {
        protected override Dictionary<char, bool>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, bool>>()?.ToDictionary(item => Conversion<string, char>.Convert((string)item.Key)!, item => Conversion<bool, bool>.Convert((bool)item.Value)!);
        }
    }    
    internal class DictOfCharBoolToDictOfObjectObject : Conversion<Dictionary<char, bool>?, string?>
    {
        protected override string? Converter(Dictionary<char, bool>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<char, string>.Convert(item.Key)!, item => (object)Conversion<bool, bool>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfCharBoolNullable : Conversion<string?, Dictionary<char, bool?>?>
    {
        protected override Dictionary<char, bool?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, bool?>>()?.ToDictionary(item => Conversion<string, char>.Convert((string)item.Key)!, item => Conversion<bool?, bool?>.Convert((bool?)item.Value)!);
        }
    }    
    internal class DictOfCharBoolNullableToDictOfObjectObject : Conversion<Dictionary<char, bool?>?, string?>
    {
        protected override string? Converter(Dictionary<char, bool?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<char, string>.Convert(item.Key)!, item => (object?)Conversion<bool?, bool?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfCharSbyte : Conversion<string?, Dictionary<char, sbyte>?>
    {
        protected override Dictionary<char, sbyte>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, long>>()?.ToDictionary(item => Conversion<string, char>.Convert((string)item.Key)!, item => Conversion<long, sbyte>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfCharSbyteToDictOfObjectObject : Conversion<Dictionary<char, sbyte>?, string?>
    {
        protected override string? Converter(Dictionary<char, sbyte>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<char, string>.Convert(item.Key)!, item => (object)Conversion<sbyte, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfCharSbyteNullable : Conversion<string?, Dictionary<char, sbyte?>?>
    {
        protected override Dictionary<char, sbyte?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, long?>>()?.ToDictionary(item => Conversion<string, char>.Convert((string)item.Key)!, item => Conversion<long?, sbyte?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfCharSbyteNullableToDictOfObjectObject : Conversion<Dictionary<char, sbyte?>?, string?>
    {
        protected override string? Converter(Dictionary<char, sbyte?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<char, string>.Convert(item.Key)!, item => (object?)Conversion<sbyte?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfCharShort : Conversion<string?, Dictionary<char, short>?>
    {
        protected override Dictionary<char, short>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, long>>()?.ToDictionary(item => Conversion<string, char>.Convert((string)item.Key)!, item => Conversion<long, short>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfCharShortToDictOfObjectObject : Conversion<Dictionary<char, short>?, string?>
    {
        protected override string? Converter(Dictionary<char, short>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<char, string>.Convert(item.Key)!, item => (object)Conversion<short, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfCharShortNullable : Conversion<string?, Dictionary<char, short?>?>
    {
        protected override Dictionary<char, short?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, long?>>()?.ToDictionary(item => Conversion<string, char>.Convert((string)item.Key)!, item => Conversion<long?, short?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfCharShortNullableToDictOfObjectObject : Conversion<Dictionary<char, short?>?, string?>
    {
        protected override string? Converter(Dictionary<char, short?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<char, string>.Convert(item.Key)!, item => (object?)Conversion<short?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfCharInt : Conversion<string?, Dictionary<char, int>?>
    {
        protected override Dictionary<char, int>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, long>>()?.ToDictionary(item => Conversion<string, char>.Convert((string)item.Key)!, item => Conversion<long, int>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfCharIntToDictOfObjectObject : Conversion<Dictionary<char, int>?, string?>
    {
        protected override string? Converter(Dictionary<char, int>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<char, string>.Convert(item.Key)!, item => (object)Conversion<int, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfCharIntNullable : Conversion<string?, Dictionary<char, int?>?>
    {
        protected override Dictionary<char, int?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, long?>>()?.ToDictionary(item => Conversion<string, char>.Convert((string)item.Key)!, item => Conversion<long?, int?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfCharIntNullableToDictOfObjectObject : Conversion<Dictionary<char, int?>?, string?>
    {
        protected override string? Converter(Dictionary<char, int?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<char, string>.Convert(item.Key)!, item => (object?)Conversion<int?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfCharLong : Conversion<string?, Dictionary<char, long>?>
    {
        protected override Dictionary<char, long>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, long>>()?.ToDictionary(item => Conversion<string, char>.Convert((string)item.Key)!, item => Conversion<long, long>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfCharLongToDictOfObjectObject : Conversion<Dictionary<char, long>?, string?>
    {
        protected override string? Converter(Dictionary<char, long>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<char, string>.Convert(item.Key)!, item => (object)Conversion<long, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfCharLongNullable : Conversion<string?, Dictionary<char, long?>?>
    {
        protected override Dictionary<char, long?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, long?>>()?.ToDictionary(item => Conversion<string, char>.Convert((string)item.Key)!, item => Conversion<long?, long?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfCharLongNullableToDictOfObjectObject : Conversion<Dictionary<char, long?>?, string?>
    {
        protected override string? Converter(Dictionary<char, long?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<char, string>.Convert(item.Key)!, item => (object?)Conversion<long?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfCharFloat : Conversion<string?, Dictionary<char, float>?>
    {
        protected override Dictionary<char, float>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, double>>()?.ToDictionary(item => Conversion<string, char>.Convert((string)item.Key)!, item => Conversion<double, float>.Convert((double)item.Value)!);
        }
    }    
    internal class DictOfCharFloatToDictOfObjectObject : Conversion<Dictionary<char, float>?, string?>
    {
        protected override string? Converter(Dictionary<char, float>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<char, string>.Convert(item.Key)!, item => (object)Conversion<float, double>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfCharFloatNullable : Conversion<string?, Dictionary<char, float?>?>
    {
        protected override Dictionary<char, float?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, double?>>()?.ToDictionary(item => Conversion<string, char>.Convert((string)item.Key)!, item => Conversion<double?, float?>.Convert((double?)item.Value)!);
        }
    }    
    internal class DictOfCharFloatNullableToDictOfObjectObject : Conversion<Dictionary<char, float?>?, string?>
    {
        protected override string? Converter(Dictionary<char, float?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<char, string>.Convert(item.Key)!, item => (object?)Conversion<float?, double?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfCharDouble : Conversion<string?, Dictionary<char, double>?>
    {
        protected override Dictionary<char, double>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, double>>()?.ToDictionary(item => Conversion<string, char>.Convert((string)item.Key)!, item => Conversion<double, double>.Convert((double)item.Value)!);
        }
    }    
    internal class DictOfCharDoubleToDictOfObjectObject : Conversion<Dictionary<char, double>?, string?>
    {
        protected override string? Converter(Dictionary<char, double>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<char, string>.Convert(item.Key)!, item => (object)Conversion<double, double>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfCharDoubleNullable : Conversion<string?, Dictionary<char, double?>?>
    {
        protected override Dictionary<char, double?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, double?>>()?.ToDictionary(item => Conversion<string, char>.Convert((string)item.Key)!, item => Conversion<double?, double?>.Convert((double?)item.Value)!);
        }
    }    
    internal class DictOfCharDoubleNullableToDictOfObjectObject : Conversion<Dictionary<char, double?>?, string?>
    {
        protected override string? Converter(Dictionary<char, double?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<char, string>.Convert(item.Key)!, item => (object?)Conversion<double?, double?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfCharChar : Conversion<string?, Dictionary<char, char>?>
    {
        protected override Dictionary<char, char>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, string>>()?.ToDictionary(item => Conversion<string, char>.Convert((string)item.Key)!, item => Conversion<string, char>.Convert((string)item.Value)!);
        }
    }    
    internal class DictOfCharCharToDictOfObjectObject : Conversion<Dictionary<char, char>?, string?>
    {
        protected override string? Converter(Dictionary<char, char>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<char, string>.Convert(item.Key)!, item => (object)Conversion<char, string>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfCharCharNullable : Conversion<string?, Dictionary<char, char?>?>
    {
        protected override Dictionary<char, char?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, string>>()?.ToDictionary(item => Conversion<string, char>.Convert((string)item.Key)!, item => Conversion<string, char?>.Convert((string)item.Value));
        }
    }    
    internal class DictOfCharCharNullableToDictOfObjectObject : Conversion<Dictionary<char, char?>?, string?>
    {
        protected override string? Converter(Dictionary<char, char?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<char, string>.Convert(item.Key)!, item => (object?)Conversion<char?, string>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfCharString : Conversion<string?, Dictionary<char, string?>?>
    {
        protected override Dictionary<char, string?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, string>>()?.ToDictionary(item => Conversion<string, char>.Convert((string)item.Key)!, item => Conversion<string, string?>.Convert((string)item.Value));
        }
    }    
    internal class DictOfCharStringToDictOfObjectObject : Conversion<Dictionary<char, string?>?, string?>
    {
        protected override string? Converter(Dictionary<char, string?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<char, string>.Convert(item.Key)!, item => (object?)Conversion<string, string>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfCharDateTime : Conversion<string?, Dictionary<char, DateTime>?>
    {
        protected override Dictionary<char, DateTime>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, long>>()?.ToDictionary(item => Conversion<string, char>.Convert((string)item.Key)!, item => Conversion<long, DateTime>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfCharDateTimeToDictOfObjectObject : Conversion<Dictionary<char, DateTime>?, string?>
    {
        protected override string? Converter(Dictionary<char, DateTime>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<char, string>.Convert(item.Key)!, item => (object)Conversion<DateTime, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfCharDateTimeNullable : Conversion<string?, Dictionary<char, DateTime?>?>
    {
        protected override Dictionary<char, DateTime?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, long?>>()?.ToDictionary(item => Conversion<string, char>.Convert((string)item.Key)!, item => Conversion<long?, DateTime?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfCharDateTimeNullableToDictOfObjectObject : Conversion<Dictionary<char, DateTime?>?, string?>
    {
        protected override string? Converter(Dictionary<char, DateTime?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<char, string>.Convert(item.Key)!, item => (object?)Conversion<DateTime?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfCharGuid : Conversion<string?, Dictionary<char, Guid>?>
    {
        protected override Dictionary<char, Guid>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, string>>()?.ToDictionary(item => Conversion<string, char>.Convert((string)item.Key)!, item => Conversion<string, Guid>.Convert((string)item.Value)!);
        }
    }    
    internal class DictOfCharGuidToDictOfObjectObject : Conversion<Dictionary<char, Guid>?, string?>
    {
        protected override string? Converter(Dictionary<char, Guid>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<char, string>.Convert(item.Key)!, item => (object)Conversion<Guid, string>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfCharGuidNullable : Conversion<string?, Dictionary<char, Guid?>?>
    {
        protected override Dictionary<char, Guid?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, string>>()?.ToDictionary(item => Conversion<string, char>.Convert((string)item.Key)!, item => Conversion<string, Guid?>.Convert((string)item.Value));
        }
    }    
    internal class DictOfCharGuidNullableToDictOfObjectObject : Conversion<Dictionary<char, Guid?>?, string?>
    {
        protected override string? Converter(Dictionary<char, Guid?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<char, string>.Convert(item.Key)!, item => (object?)Conversion<Guid?, string>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfCharDecimal : Conversion<string?, Dictionary<char, decimal>?>
    {
        protected override Dictionary<char, decimal>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, long>>()?.ToDictionary(item => Conversion<string, char>.Convert((string)item.Key)!, item => Conversion<long, decimal>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfCharDecimalToDictOfObjectObject : Conversion<Dictionary<char, decimal>?, string?>
    {
        protected override string? Converter(Dictionary<char, decimal>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<char, string>.Convert(item.Key)!, item => (object)Conversion<decimal, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfCharDecimalNullable : Conversion<string?, Dictionary<char, decimal?>?>
    {
        protected override Dictionary<char, decimal?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, long?>>()?.ToDictionary(item => Conversion<string, char>.Convert((string)item.Key)!, item => Conversion<long?, decimal?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfCharDecimalNullableToDictOfObjectObject : Conversion<Dictionary<char, decimal?>?, string?>
    {
        protected override string? Converter(Dictionary<char, decimal?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<char, string>.Convert(item.Key)!, item => (object?)Conversion<decimal?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfCharCompressedString : Conversion<string?, Dictionary<char, CompressedString?>?>
    {
        protected override Dictionary<char, CompressedString?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, byte[]>>()?.ToDictionary(item => Conversion<string, char>.Convert((string)item.Key)!, item => Conversion<byte[], CompressedString?>.Convert((byte[])item.Value));
        }
    }    
    internal class DictOfCharCompressedStringToDictOfObjectObject : Conversion<Dictionary<char, CompressedString?>?, string?>
    {
        protected override string? Converter(Dictionary<char, CompressedString?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<char, string>.Convert(item.Key)!, item => (object?)Conversion<CompressedString, byte[]>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfStringBool : Conversion<string?, Dictionary<string, bool>?>
    {
        protected override Dictionary<string, bool>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, bool>>()?.ToDictionary(item => Conversion<string, string>.Convert((string)item.Key)!, item => Conversion<bool, bool>.Convert((bool)item.Value)!);
        }
    }    
    internal class DictOfStringBoolToDictOfObjectObject : Conversion<Dictionary<string, bool>?, string?>
    {
        protected override string? Converter(Dictionary<string, bool>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<string, string>.Convert(item.Key)!, item => (object)Conversion<bool, bool>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfStringBoolNullable : Conversion<string?, Dictionary<string, bool?>?>
    {
        protected override Dictionary<string, bool?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, bool?>>()?.ToDictionary(item => Conversion<string, string>.Convert((string)item.Key)!, item => Conversion<bool?, bool?>.Convert((bool?)item.Value)!);
        }
    }    
    internal class DictOfStringBoolNullableToDictOfObjectObject : Conversion<Dictionary<string, bool?>?, string?>
    {
        protected override string? Converter(Dictionary<string, bool?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<string, string>.Convert(item.Key)!, item => (object?)Conversion<bool?, bool?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfStringSbyte : Conversion<string?, Dictionary<string, sbyte>?>
    {
        protected override Dictionary<string, sbyte>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, long>>()?.ToDictionary(item => Conversion<string, string>.Convert((string)item.Key)!, item => Conversion<long, sbyte>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfStringSbyteToDictOfObjectObject : Conversion<Dictionary<string, sbyte>?, string?>
    {
        protected override string? Converter(Dictionary<string, sbyte>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<string, string>.Convert(item.Key)!, item => (object)Conversion<sbyte, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfStringSbyteNullable : Conversion<string?, Dictionary<string, sbyte?>?>
    {
        protected override Dictionary<string, sbyte?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, long?>>()?.ToDictionary(item => Conversion<string, string>.Convert((string)item.Key)!, item => Conversion<long?, sbyte?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfStringSbyteNullableToDictOfObjectObject : Conversion<Dictionary<string, sbyte?>?, string?>
    {
        protected override string? Converter(Dictionary<string, sbyte?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<string, string>.Convert(item.Key)!, item => (object?)Conversion<sbyte?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfStringShort : Conversion<string?, Dictionary<string, short>?>
    {
        protected override Dictionary<string, short>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, long>>()?.ToDictionary(item => Conversion<string, string>.Convert((string)item.Key)!, item => Conversion<long, short>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfStringShortToDictOfObjectObject : Conversion<Dictionary<string, short>?, string?>
    {
        protected override string? Converter(Dictionary<string, short>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<string, string>.Convert(item.Key)!, item => (object)Conversion<short, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfStringShortNullable : Conversion<string?, Dictionary<string, short?>?>
    {
        protected override Dictionary<string, short?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, long?>>()?.ToDictionary(item => Conversion<string, string>.Convert((string)item.Key)!, item => Conversion<long?, short?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfStringShortNullableToDictOfObjectObject : Conversion<Dictionary<string, short?>?, string?>
    {
        protected override string? Converter(Dictionary<string, short?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<string, string>.Convert(item.Key)!, item => (object?)Conversion<short?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfStringInt : Conversion<string?, Dictionary<string, int>?>
    {
        protected override Dictionary<string, int>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, long>>()?.ToDictionary(item => Conversion<string, string>.Convert((string)item.Key)!, item => Conversion<long, int>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfStringIntToDictOfObjectObject : Conversion<Dictionary<string, int>?, string?>
    {
        protected override string? Converter(Dictionary<string, int>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<string, string>.Convert(item.Key)!, item => (object)Conversion<int, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfStringIntNullable : Conversion<string?, Dictionary<string, int?>?>
    {
        protected override Dictionary<string, int?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, long?>>()?.ToDictionary(item => Conversion<string, string>.Convert((string)item.Key)!, item => Conversion<long?, int?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfStringIntNullableToDictOfObjectObject : Conversion<Dictionary<string, int?>?, string?>
    {
        protected override string? Converter(Dictionary<string, int?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<string, string>.Convert(item.Key)!, item => (object?)Conversion<int?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfStringLong : Conversion<string?, Dictionary<string, long>?>
    {
        protected override Dictionary<string, long>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, long>>()?.ToDictionary(item => Conversion<string, string>.Convert((string)item.Key)!, item => Conversion<long, long>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfStringLongToDictOfObjectObject : Conversion<Dictionary<string, long>?, string?>
    {
        protected override string? Converter(Dictionary<string, long>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<string, string>.Convert(item.Key)!, item => (object)Conversion<long, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfStringLongNullable : Conversion<string?, Dictionary<string, long?>?>
    {
        protected override Dictionary<string, long?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, long?>>()?.ToDictionary(item => Conversion<string, string>.Convert((string)item.Key)!, item => Conversion<long?, long?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfStringLongNullableToDictOfObjectObject : Conversion<Dictionary<string, long?>?, string?>
    {
        protected override string? Converter(Dictionary<string, long?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<string, string>.Convert(item.Key)!, item => (object?)Conversion<long?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfStringFloat : Conversion<string?, Dictionary<string, float>?>
    {
        protected override Dictionary<string, float>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, double>>()?.ToDictionary(item => Conversion<string, string>.Convert((string)item.Key)!, item => Conversion<double, float>.Convert((double)item.Value)!);
        }
    }    
    internal class DictOfStringFloatToDictOfObjectObject : Conversion<Dictionary<string, float>?, string?>
    {
        protected override string? Converter(Dictionary<string, float>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<string, string>.Convert(item.Key)!, item => (object)Conversion<float, double>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfStringFloatNullable : Conversion<string?, Dictionary<string, float?>?>
    {
        protected override Dictionary<string, float?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, double?>>()?.ToDictionary(item => Conversion<string, string>.Convert((string)item.Key)!, item => Conversion<double?, float?>.Convert((double?)item.Value)!);
        }
    }    
    internal class DictOfStringFloatNullableToDictOfObjectObject : Conversion<Dictionary<string, float?>?, string?>
    {
        protected override string? Converter(Dictionary<string, float?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<string, string>.Convert(item.Key)!, item => (object?)Conversion<float?, double?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfStringDouble : Conversion<string?, Dictionary<string, double>?>
    {
        protected override Dictionary<string, double>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, double>>()?.ToDictionary(item => Conversion<string, string>.Convert((string)item.Key)!, item => Conversion<double, double>.Convert((double)item.Value)!);
        }
    }    
    internal class DictOfStringDoubleToDictOfObjectObject : Conversion<Dictionary<string, double>?, string?>
    {
        protected override string? Converter(Dictionary<string, double>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<string, string>.Convert(item.Key)!, item => (object)Conversion<double, double>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfStringDoubleNullable : Conversion<string?, Dictionary<string, double?>?>
    {
        protected override Dictionary<string, double?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, double?>>()?.ToDictionary(item => Conversion<string, string>.Convert((string)item.Key)!, item => Conversion<double?, double?>.Convert((double?)item.Value)!);
        }
    }    
    internal class DictOfStringDoubleNullableToDictOfObjectObject : Conversion<Dictionary<string, double?>?, string?>
    {
        protected override string? Converter(Dictionary<string, double?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<string, string>.Convert(item.Key)!, item => (object?)Conversion<double?, double?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfStringChar : Conversion<string?, Dictionary<string, char>?>
    {
        protected override Dictionary<string, char>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, string>>()?.ToDictionary(item => Conversion<string, string>.Convert((string)item.Key)!, item => Conversion<string, char>.Convert((string)item.Value)!);
        }
    }    
    internal class DictOfStringCharToDictOfObjectObject : Conversion<Dictionary<string, char>?, string?>
    {
        protected override string? Converter(Dictionary<string, char>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<string, string>.Convert(item.Key)!, item => (object)Conversion<char, string>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfStringCharNullable : Conversion<string?, Dictionary<string, char?>?>
    {
        protected override Dictionary<string, char?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, string>>()?.ToDictionary(item => Conversion<string, string>.Convert((string)item.Key)!, item => Conversion<string, char?>.Convert((string)item.Value));
        }
    }    
    internal class DictOfStringCharNullableToDictOfObjectObject : Conversion<Dictionary<string, char?>?, string?>
    {
        protected override string? Converter(Dictionary<string, char?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<string, string>.Convert(item.Key)!, item => (object?)Conversion<char?, string>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfStringString : Conversion<string?, Dictionary<string, string?>?>
    {
        protected override Dictionary<string, string?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, string>>()?.ToDictionary(item => Conversion<string, string>.Convert((string)item.Key)!, item => Conversion<string, string?>.Convert((string)item.Value));
        }
    }    
    internal class DictOfStringStringToDictOfObjectObject : Conversion<Dictionary<string, string?>?, string?>
    {
        protected override string? Converter(Dictionary<string, string?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<string, string>.Convert(item.Key)!, item => (object?)Conversion<string, string>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfStringDateTime : Conversion<string?, Dictionary<string, DateTime>?>
    {
        protected override Dictionary<string, DateTime>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, long>>()?.ToDictionary(item => Conversion<string, string>.Convert((string)item.Key)!, item => Conversion<long, DateTime>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfStringDateTimeToDictOfObjectObject : Conversion<Dictionary<string, DateTime>?, string?>
    {
        protected override string? Converter(Dictionary<string, DateTime>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<string, string>.Convert(item.Key)!, item => (object)Conversion<DateTime, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfStringDateTimeNullable : Conversion<string?, Dictionary<string, DateTime?>?>
    {
        protected override Dictionary<string, DateTime?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, long?>>()?.ToDictionary(item => Conversion<string, string>.Convert((string)item.Key)!, item => Conversion<long?, DateTime?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfStringDateTimeNullableToDictOfObjectObject : Conversion<Dictionary<string, DateTime?>?, string?>
    {
        protected override string? Converter(Dictionary<string, DateTime?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<string, string>.Convert(item.Key)!, item => (object?)Conversion<DateTime?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfStringGuid : Conversion<string?, Dictionary<string, Guid>?>
    {
        protected override Dictionary<string, Guid>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, string>>()?.ToDictionary(item => Conversion<string, string>.Convert((string)item.Key)!, item => Conversion<string, Guid>.Convert((string)item.Value)!);
        }
    }    
    internal class DictOfStringGuidToDictOfObjectObject : Conversion<Dictionary<string, Guid>?, string?>
    {
        protected override string? Converter(Dictionary<string, Guid>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<string, string>.Convert(item.Key)!, item => (object)Conversion<Guid, string>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfStringGuidNullable : Conversion<string?, Dictionary<string, Guid?>?>
    {
        protected override Dictionary<string, Guid?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, string>>()?.ToDictionary(item => Conversion<string, string>.Convert((string)item.Key)!, item => Conversion<string, Guid?>.Convert((string)item.Value));
        }
    }    
    internal class DictOfStringGuidNullableToDictOfObjectObject : Conversion<Dictionary<string, Guid?>?, string?>
    {
        protected override string? Converter(Dictionary<string, Guid?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<string, string>.Convert(item.Key)!, item => (object?)Conversion<Guid?, string>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfStringDecimal : Conversion<string?, Dictionary<string, decimal>?>
    {
        protected override Dictionary<string, decimal>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, long>>()?.ToDictionary(item => Conversion<string, string>.Convert((string)item.Key)!, item => Conversion<long, decimal>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfStringDecimalToDictOfObjectObject : Conversion<Dictionary<string, decimal>?, string?>
    {
        protected override string? Converter(Dictionary<string, decimal>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<string, string>.Convert(item.Key)!, item => (object)Conversion<decimal, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfStringDecimalNullable : Conversion<string?, Dictionary<string, decimal?>?>
    {
        protected override Dictionary<string, decimal?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, long?>>()?.ToDictionary(item => Conversion<string, string>.Convert((string)item.Key)!, item => Conversion<long?, decimal?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfStringDecimalNullableToDictOfObjectObject : Conversion<Dictionary<string, decimal?>?, string?>
    {
        protected override string? Converter(Dictionary<string, decimal?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<string, string>.Convert(item.Key)!, item => (object?)Conversion<decimal?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfStringCompressedString : Conversion<string?, Dictionary<string, CompressedString?>?>
    {
        protected override Dictionary<string, CompressedString?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, byte[]>>()?.ToDictionary(item => Conversion<string, string>.Convert((string)item.Key)!, item => Conversion<byte[], CompressedString?>.Convert((byte[])item.Value));
        }
    }    
    internal class DictOfStringCompressedStringToDictOfObjectObject : Conversion<Dictionary<string, CompressedString?>?, string?>
    {
        protected override string? Converter(Dictionary<string, CompressedString?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<string, string>.Convert(item.Key)!, item => (object?)Conversion<CompressedString, byte[]>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDateTimeBool : Conversion<string?, Dictionary<DateTime, bool>?>
    {
        protected override Dictionary<DateTime, bool>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, bool>>()?.ToDictionary(item => Conversion<long, DateTime>.Convert((long)item.Key), item => Conversion<bool, bool>.Convert((bool)item.Value)!);
        }
    }    
    internal class DictOfDateTimeBoolToDictOfObjectObject : Conversion<Dictionary<DateTime, bool>?, string?>
    {
        protected override string? Converter(Dictionary<DateTime, bool>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<DateTime, long>.Convert(item.Key), item => (object)Conversion<bool, bool>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDateTimeBoolNullable : Conversion<string?, Dictionary<DateTime, bool?>?>
    {
        protected override Dictionary<DateTime, bool?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, bool?>>()?.ToDictionary(item => Conversion<long, DateTime>.Convert((long)item.Key), item => Conversion<bool?, bool?>.Convert((bool?)item.Value)!);
        }
    }    
    internal class DictOfDateTimeBoolNullableToDictOfObjectObject : Conversion<Dictionary<DateTime, bool?>?, string?>
    {
        protected override string? Converter(Dictionary<DateTime, bool?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<DateTime, long>.Convert(item.Key), item => (object?)Conversion<bool?, bool?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDateTimeSbyte : Conversion<string?, Dictionary<DateTime, sbyte>?>
    {
        protected override Dictionary<DateTime, sbyte>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long>>()?.ToDictionary(item => Conversion<long, DateTime>.Convert((long)item.Key), item => Conversion<long, sbyte>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfDateTimeSbyteToDictOfObjectObject : Conversion<Dictionary<DateTime, sbyte>?, string?>
    {
        protected override string? Converter(Dictionary<DateTime, sbyte>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<DateTime, long>.Convert(item.Key), item => (object)Conversion<sbyte, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDateTimeSbyteNullable : Conversion<string?, Dictionary<DateTime, sbyte?>?>
    {
        protected override Dictionary<DateTime, sbyte?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long?>>()?.ToDictionary(item => Conversion<long, DateTime>.Convert((long)item.Key), item => Conversion<long?, sbyte?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfDateTimeSbyteNullableToDictOfObjectObject : Conversion<Dictionary<DateTime, sbyte?>?, string?>
    {
        protected override string? Converter(Dictionary<DateTime, sbyte?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<DateTime, long>.Convert(item.Key), item => (object?)Conversion<sbyte?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDateTimeShort : Conversion<string?, Dictionary<DateTime, short>?>
    {
        protected override Dictionary<DateTime, short>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long>>()?.ToDictionary(item => Conversion<long, DateTime>.Convert((long)item.Key), item => Conversion<long, short>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfDateTimeShortToDictOfObjectObject : Conversion<Dictionary<DateTime, short>?, string?>
    {
        protected override string? Converter(Dictionary<DateTime, short>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<DateTime, long>.Convert(item.Key), item => (object)Conversion<short, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDateTimeShortNullable : Conversion<string?, Dictionary<DateTime, short?>?>
    {
        protected override Dictionary<DateTime, short?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long?>>()?.ToDictionary(item => Conversion<long, DateTime>.Convert((long)item.Key), item => Conversion<long?, short?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfDateTimeShortNullableToDictOfObjectObject : Conversion<Dictionary<DateTime, short?>?, string?>
    {
        protected override string? Converter(Dictionary<DateTime, short?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<DateTime, long>.Convert(item.Key), item => (object?)Conversion<short?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDateTimeInt : Conversion<string?, Dictionary<DateTime, int>?>
    {
        protected override Dictionary<DateTime, int>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long>>()?.ToDictionary(item => Conversion<long, DateTime>.Convert((long)item.Key), item => Conversion<long, int>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfDateTimeIntToDictOfObjectObject : Conversion<Dictionary<DateTime, int>?, string?>
    {
        protected override string? Converter(Dictionary<DateTime, int>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<DateTime, long>.Convert(item.Key), item => (object)Conversion<int, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDateTimeIntNullable : Conversion<string?, Dictionary<DateTime, int?>?>
    {
        protected override Dictionary<DateTime, int?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long?>>()?.ToDictionary(item => Conversion<long, DateTime>.Convert((long)item.Key), item => Conversion<long?, int?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfDateTimeIntNullableToDictOfObjectObject : Conversion<Dictionary<DateTime, int?>?, string?>
    {
        protected override string? Converter(Dictionary<DateTime, int?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<DateTime, long>.Convert(item.Key), item => (object?)Conversion<int?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDateTimeLong : Conversion<string?, Dictionary<DateTime, long>?>
    {
        protected override Dictionary<DateTime, long>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long>>()?.ToDictionary(item => Conversion<long, DateTime>.Convert((long)item.Key), item => Conversion<long, long>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfDateTimeLongToDictOfObjectObject : Conversion<Dictionary<DateTime, long>?, string?>
    {
        protected override string? Converter(Dictionary<DateTime, long>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<DateTime, long>.Convert(item.Key), item => (object)Conversion<long, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDateTimeLongNullable : Conversion<string?, Dictionary<DateTime, long?>?>
    {
        protected override Dictionary<DateTime, long?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long?>>()?.ToDictionary(item => Conversion<long, DateTime>.Convert((long)item.Key), item => Conversion<long?, long?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfDateTimeLongNullableToDictOfObjectObject : Conversion<Dictionary<DateTime, long?>?, string?>
    {
        protected override string? Converter(Dictionary<DateTime, long?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<DateTime, long>.Convert(item.Key), item => (object?)Conversion<long?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDateTimeFloat : Conversion<string?, Dictionary<DateTime, float>?>
    {
        protected override Dictionary<DateTime, float>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, double>>()?.ToDictionary(item => Conversion<long, DateTime>.Convert((long)item.Key), item => Conversion<double, float>.Convert((double)item.Value)!);
        }
    }    
    internal class DictOfDateTimeFloatToDictOfObjectObject : Conversion<Dictionary<DateTime, float>?, string?>
    {
        protected override string? Converter(Dictionary<DateTime, float>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<DateTime, long>.Convert(item.Key), item => (object)Conversion<float, double>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDateTimeFloatNullable : Conversion<string?, Dictionary<DateTime, float?>?>
    {
        protected override Dictionary<DateTime, float?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, double?>>()?.ToDictionary(item => Conversion<long, DateTime>.Convert((long)item.Key), item => Conversion<double?, float?>.Convert((double?)item.Value)!);
        }
    }    
    internal class DictOfDateTimeFloatNullableToDictOfObjectObject : Conversion<Dictionary<DateTime, float?>?, string?>
    {
        protected override string? Converter(Dictionary<DateTime, float?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<DateTime, long>.Convert(item.Key), item => (object?)Conversion<float?, double?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDateTimeDouble : Conversion<string?, Dictionary<DateTime, double>?>
    {
        protected override Dictionary<DateTime, double>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, double>>()?.ToDictionary(item => Conversion<long, DateTime>.Convert((long)item.Key), item => Conversion<double, double>.Convert((double)item.Value)!);
        }
    }    
    internal class DictOfDateTimeDoubleToDictOfObjectObject : Conversion<Dictionary<DateTime, double>?, string?>
    {
        protected override string? Converter(Dictionary<DateTime, double>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<DateTime, long>.Convert(item.Key), item => (object)Conversion<double, double>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDateTimeDoubleNullable : Conversion<string?, Dictionary<DateTime, double?>?>
    {
        protected override Dictionary<DateTime, double?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, double?>>()?.ToDictionary(item => Conversion<long, DateTime>.Convert((long)item.Key), item => Conversion<double?, double?>.Convert((double?)item.Value)!);
        }
    }    
    internal class DictOfDateTimeDoubleNullableToDictOfObjectObject : Conversion<Dictionary<DateTime, double?>?, string?>
    {
        protected override string? Converter(Dictionary<DateTime, double?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<DateTime, long>.Convert(item.Key), item => (object?)Conversion<double?, double?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDateTimeChar : Conversion<string?, Dictionary<DateTime, char>?>
    {
        protected override Dictionary<DateTime, char>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, string>>()?.ToDictionary(item => Conversion<long, DateTime>.Convert((long)item.Key), item => Conversion<string, char>.Convert((string)item.Value)!);
        }
    }    
    internal class DictOfDateTimeCharToDictOfObjectObject : Conversion<Dictionary<DateTime, char>?, string?>
    {
        protected override string? Converter(Dictionary<DateTime, char>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<DateTime, long>.Convert(item.Key), item => (object)Conversion<char, string>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDateTimeCharNullable : Conversion<string?, Dictionary<DateTime, char?>?>
    {
        protected override Dictionary<DateTime, char?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, string>>()?.ToDictionary(item => Conversion<long, DateTime>.Convert((long)item.Key), item => Conversion<string, char?>.Convert((string)item.Value));
        }
    }    
    internal class DictOfDateTimeCharNullableToDictOfObjectObject : Conversion<Dictionary<DateTime, char?>?, string?>
    {
        protected override string? Converter(Dictionary<DateTime, char?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<DateTime, long>.Convert(item.Key), item => (object?)Conversion<char?, string>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDateTimeString : Conversion<string?, Dictionary<DateTime, string?>?>
    {
        protected override Dictionary<DateTime, string?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, string>>()?.ToDictionary(item => Conversion<long, DateTime>.Convert((long)item.Key), item => Conversion<string, string?>.Convert((string)item.Value));
        }
    }    
    internal class DictOfDateTimeStringToDictOfObjectObject : Conversion<Dictionary<DateTime, string?>?, string?>
    {
        protected override string? Converter(Dictionary<DateTime, string?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<DateTime, long>.Convert(item.Key), item => (object?)Conversion<string, string>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDateTimeDateTime : Conversion<string?, Dictionary<DateTime, DateTime>?>
    {
        protected override Dictionary<DateTime, DateTime>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long>>()?.ToDictionary(item => Conversion<long, DateTime>.Convert((long)item.Key), item => Conversion<long, DateTime>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfDateTimeDateTimeToDictOfObjectObject : Conversion<Dictionary<DateTime, DateTime>?, string?>
    {
        protected override string? Converter(Dictionary<DateTime, DateTime>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<DateTime, long>.Convert(item.Key), item => (object)Conversion<DateTime, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDateTimeDateTimeNullable : Conversion<string?, Dictionary<DateTime, DateTime?>?>
    {
        protected override Dictionary<DateTime, DateTime?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long?>>()?.ToDictionary(item => Conversion<long, DateTime>.Convert((long)item.Key), item => Conversion<long?, DateTime?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfDateTimeDateTimeNullableToDictOfObjectObject : Conversion<Dictionary<DateTime, DateTime?>?, string?>
    {
        protected override string? Converter(Dictionary<DateTime, DateTime?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<DateTime, long>.Convert(item.Key), item => (object?)Conversion<DateTime?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDateTimeGuid : Conversion<string?, Dictionary<DateTime, Guid>?>
    {
        protected override Dictionary<DateTime, Guid>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, string>>()?.ToDictionary(item => Conversion<long, DateTime>.Convert((long)item.Key), item => Conversion<string, Guid>.Convert((string)item.Value)!);
        }
    }    
    internal class DictOfDateTimeGuidToDictOfObjectObject : Conversion<Dictionary<DateTime, Guid>?, string?>
    {
        protected override string? Converter(Dictionary<DateTime, Guid>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<DateTime, long>.Convert(item.Key), item => (object)Conversion<Guid, string>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDateTimeGuidNullable : Conversion<string?, Dictionary<DateTime, Guid?>?>
    {
        protected override Dictionary<DateTime, Guid?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, string>>()?.ToDictionary(item => Conversion<long, DateTime>.Convert((long)item.Key), item => Conversion<string, Guid?>.Convert((string)item.Value));
        }
    }    
    internal class DictOfDateTimeGuidNullableToDictOfObjectObject : Conversion<Dictionary<DateTime, Guid?>?, string?>
    {
        protected override string? Converter(Dictionary<DateTime, Guid?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<DateTime, long>.Convert(item.Key), item => (object?)Conversion<Guid?, string>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDateTimeDecimal : Conversion<string?, Dictionary<DateTime, decimal>?>
    {
        protected override Dictionary<DateTime, decimal>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long>>()?.ToDictionary(item => Conversion<long, DateTime>.Convert((long)item.Key), item => Conversion<long, decimal>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfDateTimeDecimalToDictOfObjectObject : Conversion<Dictionary<DateTime, decimal>?, string?>
    {
        protected override string? Converter(Dictionary<DateTime, decimal>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<DateTime, long>.Convert(item.Key), item => (object)Conversion<decimal, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDateTimeDecimalNullable : Conversion<string?, Dictionary<DateTime, decimal?>?>
    {
        protected override Dictionary<DateTime, decimal?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long?>>()?.ToDictionary(item => Conversion<long, DateTime>.Convert((long)item.Key), item => Conversion<long?, decimal?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfDateTimeDecimalNullableToDictOfObjectObject : Conversion<Dictionary<DateTime, decimal?>?, string?>
    {
        protected override string? Converter(Dictionary<DateTime, decimal?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<DateTime, long>.Convert(item.Key), item => (object?)Conversion<decimal?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDateTimeCompressedString : Conversion<string?, Dictionary<DateTime, CompressedString?>?>
    {
        protected override Dictionary<DateTime, CompressedString?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, byte[]>>()?.ToDictionary(item => Conversion<long, DateTime>.Convert((long)item.Key), item => Conversion<byte[], CompressedString?>.Convert((byte[])item.Value));
        }
    }    
    internal class DictOfDateTimeCompressedStringToDictOfObjectObject : Conversion<Dictionary<DateTime, CompressedString?>?, string?>
    {
        protected override string? Converter(Dictionary<DateTime, CompressedString?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<DateTime, long>.Convert(item.Key), item => (object?)Conversion<CompressedString, byte[]>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfGuidBool : Conversion<string?, Dictionary<Guid, bool>?>
    {
        protected override Dictionary<Guid, bool>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, bool>>()?.ToDictionary(item => Conversion<string, Guid>.Convert((string)item.Key)!, item => Conversion<bool, bool>.Convert((bool)item.Value)!);
        }
    }    
    internal class DictOfGuidBoolToDictOfObjectObject : Conversion<Dictionary<Guid, bool>?, string?>
    {
        protected override string? Converter(Dictionary<Guid, bool>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<Guid, string>.Convert(item.Key)!, item => (object)Conversion<bool, bool>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfGuidBoolNullable : Conversion<string?, Dictionary<Guid, bool?>?>
    {
        protected override Dictionary<Guid, bool?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, bool?>>()?.ToDictionary(item => Conversion<string, Guid>.Convert((string)item.Key)!, item => Conversion<bool?, bool?>.Convert((bool?)item.Value)!);
        }
    }    
    internal class DictOfGuidBoolNullableToDictOfObjectObject : Conversion<Dictionary<Guid, bool?>?, string?>
    {
        protected override string? Converter(Dictionary<Guid, bool?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<Guid, string>.Convert(item.Key)!, item => (object?)Conversion<bool?, bool?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfGuidSbyte : Conversion<string?, Dictionary<Guid, sbyte>?>
    {
        protected override Dictionary<Guid, sbyte>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, long>>()?.ToDictionary(item => Conversion<string, Guid>.Convert((string)item.Key)!, item => Conversion<long, sbyte>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfGuidSbyteToDictOfObjectObject : Conversion<Dictionary<Guid, sbyte>?, string?>
    {
        protected override string? Converter(Dictionary<Guid, sbyte>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<Guid, string>.Convert(item.Key)!, item => (object)Conversion<sbyte, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfGuidSbyteNullable : Conversion<string?, Dictionary<Guid, sbyte?>?>
    {
        protected override Dictionary<Guid, sbyte?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, long?>>()?.ToDictionary(item => Conversion<string, Guid>.Convert((string)item.Key)!, item => Conversion<long?, sbyte?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfGuidSbyteNullableToDictOfObjectObject : Conversion<Dictionary<Guid, sbyte?>?, string?>
    {
        protected override string? Converter(Dictionary<Guid, sbyte?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<Guid, string>.Convert(item.Key)!, item => (object?)Conversion<sbyte?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfGuidShort : Conversion<string?, Dictionary<Guid, short>?>
    {
        protected override Dictionary<Guid, short>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, long>>()?.ToDictionary(item => Conversion<string, Guid>.Convert((string)item.Key)!, item => Conversion<long, short>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfGuidShortToDictOfObjectObject : Conversion<Dictionary<Guid, short>?, string?>
    {
        protected override string? Converter(Dictionary<Guid, short>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<Guid, string>.Convert(item.Key)!, item => (object)Conversion<short, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfGuidShortNullable : Conversion<string?, Dictionary<Guid, short?>?>
    {
        protected override Dictionary<Guid, short?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, long?>>()?.ToDictionary(item => Conversion<string, Guid>.Convert((string)item.Key)!, item => Conversion<long?, short?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfGuidShortNullableToDictOfObjectObject : Conversion<Dictionary<Guid, short?>?, string?>
    {
        protected override string? Converter(Dictionary<Guid, short?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<Guid, string>.Convert(item.Key)!, item => (object?)Conversion<short?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfGuidInt : Conversion<string?, Dictionary<Guid, int>?>
    {
        protected override Dictionary<Guid, int>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, long>>()?.ToDictionary(item => Conversion<string, Guid>.Convert((string)item.Key)!, item => Conversion<long, int>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfGuidIntToDictOfObjectObject : Conversion<Dictionary<Guid, int>?, string?>
    {
        protected override string? Converter(Dictionary<Guid, int>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<Guid, string>.Convert(item.Key)!, item => (object)Conversion<int, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfGuidIntNullable : Conversion<string?, Dictionary<Guid, int?>?>
    {
        protected override Dictionary<Guid, int?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, long?>>()?.ToDictionary(item => Conversion<string, Guid>.Convert((string)item.Key)!, item => Conversion<long?, int?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfGuidIntNullableToDictOfObjectObject : Conversion<Dictionary<Guid, int?>?, string?>
    {
        protected override string? Converter(Dictionary<Guid, int?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<Guid, string>.Convert(item.Key)!, item => (object?)Conversion<int?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfGuidLong : Conversion<string?, Dictionary<Guid, long>?>
    {
        protected override Dictionary<Guid, long>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, long>>()?.ToDictionary(item => Conversion<string, Guid>.Convert((string)item.Key)!, item => Conversion<long, long>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfGuidLongToDictOfObjectObject : Conversion<Dictionary<Guid, long>?, string?>
    {
        protected override string? Converter(Dictionary<Guid, long>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<Guid, string>.Convert(item.Key)!, item => (object)Conversion<long, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfGuidLongNullable : Conversion<string?, Dictionary<Guid, long?>?>
    {
        protected override Dictionary<Guid, long?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, long?>>()?.ToDictionary(item => Conversion<string, Guid>.Convert((string)item.Key)!, item => Conversion<long?, long?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfGuidLongNullableToDictOfObjectObject : Conversion<Dictionary<Guid, long?>?, string?>
    {
        protected override string? Converter(Dictionary<Guid, long?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<Guid, string>.Convert(item.Key)!, item => (object?)Conversion<long?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfGuidFloat : Conversion<string?, Dictionary<Guid, float>?>
    {
        protected override Dictionary<Guid, float>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, double>>()?.ToDictionary(item => Conversion<string, Guid>.Convert((string)item.Key)!, item => Conversion<double, float>.Convert((double)item.Value)!);
        }
    }    
    internal class DictOfGuidFloatToDictOfObjectObject : Conversion<Dictionary<Guid, float>?, string?>
    {
        protected override string? Converter(Dictionary<Guid, float>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<Guid, string>.Convert(item.Key)!, item => (object)Conversion<float, double>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfGuidFloatNullable : Conversion<string?, Dictionary<Guid, float?>?>
    {
        protected override Dictionary<Guid, float?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, double?>>()?.ToDictionary(item => Conversion<string, Guid>.Convert((string)item.Key)!, item => Conversion<double?, float?>.Convert((double?)item.Value)!);
        }
    }    
    internal class DictOfGuidFloatNullableToDictOfObjectObject : Conversion<Dictionary<Guid, float?>?, string?>
    {
        protected override string? Converter(Dictionary<Guid, float?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<Guid, string>.Convert(item.Key)!, item => (object?)Conversion<float?, double?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfGuidDouble : Conversion<string?, Dictionary<Guid, double>?>
    {
        protected override Dictionary<Guid, double>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, double>>()?.ToDictionary(item => Conversion<string, Guid>.Convert((string)item.Key)!, item => Conversion<double, double>.Convert((double)item.Value)!);
        }
    }    
    internal class DictOfGuidDoubleToDictOfObjectObject : Conversion<Dictionary<Guid, double>?, string?>
    {
        protected override string? Converter(Dictionary<Guid, double>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<Guid, string>.Convert(item.Key)!, item => (object)Conversion<double, double>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfGuidDoubleNullable : Conversion<string?, Dictionary<Guid, double?>?>
    {
        protected override Dictionary<Guid, double?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, double?>>()?.ToDictionary(item => Conversion<string, Guid>.Convert((string)item.Key)!, item => Conversion<double?, double?>.Convert((double?)item.Value)!);
        }
    }    
    internal class DictOfGuidDoubleNullableToDictOfObjectObject : Conversion<Dictionary<Guid, double?>?, string?>
    {
        protected override string? Converter(Dictionary<Guid, double?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<Guid, string>.Convert(item.Key)!, item => (object?)Conversion<double?, double?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfGuidChar : Conversion<string?, Dictionary<Guid, char>?>
    {
        protected override Dictionary<Guid, char>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, string>>()?.ToDictionary(item => Conversion<string, Guid>.Convert((string)item.Key)!, item => Conversion<string, char>.Convert((string)item.Value)!);
        }
    }    
    internal class DictOfGuidCharToDictOfObjectObject : Conversion<Dictionary<Guid, char>?, string?>
    {
        protected override string? Converter(Dictionary<Guid, char>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<Guid, string>.Convert(item.Key)!, item => (object)Conversion<char, string>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfGuidCharNullable : Conversion<string?, Dictionary<Guid, char?>?>
    {
        protected override Dictionary<Guid, char?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, string>>()?.ToDictionary(item => Conversion<string, Guid>.Convert((string)item.Key)!, item => Conversion<string, char?>.Convert((string)item.Value));
        }
    }    
    internal class DictOfGuidCharNullableToDictOfObjectObject : Conversion<Dictionary<Guid, char?>?, string?>
    {
        protected override string? Converter(Dictionary<Guid, char?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<Guid, string>.Convert(item.Key)!, item => (object?)Conversion<char?, string>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfGuidString : Conversion<string?, Dictionary<Guid, string?>?>
    {
        protected override Dictionary<Guid, string?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, string>>()?.ToDictionary(item => Conversion<string, Guid>.Convert((string)item.Key)!, item => Conversion<string, string?>.Convert((string)item.Value));
        }
    }    
    internal class DictOfGuidStringToDictOfObjectObject : Conversion<Dictionary<Guid, string?>?, string?>
    {
        protected override string? Converter(Dictionary<Guid, string?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<Guid, string>.Convert(item.Key)!, item => (object?)Conversion<string, string>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfGuidDateTime : Conversion<string?, Dictionary<Guid, DateTime>?>
    {
        protected override Dictionary<Guid, DateTime>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, long>>()?.ToDictionary(item => Conversion<string, Guid>.Convert((string)item.Key)!, item => Conversion<long, DateTime>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfGuidDateTimeToDictOfObjectObject : Conversion<Dictionary<Guid, DateTime>?, string?>
    {
        protected override string? Converter(Dictionary<Guid, DateTime>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<Guid, string>.Convert(item.Key)!, item => (object)Conversion<DateTime, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfGuidDateTimeNullable : Conversion<string?, Dictionary<Guid, DateTime?>?>
    {
        protected override Dictionary<Guid, DateTime?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, long?>>()?.ToDictionary(item => Conversion<string, Guid>.Convert((string)item.Key)!, item => Conversion<long?, DateTime?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfGuidDateTimeNullableToDictOfObjectObject : Conversion<Dictionary<Guid, DateTime?>?, string?>
    {
        protected override string? Converter(Dictionary<Guid, DateTime?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<Guid, string>.Convert(item.Key)!, item => (object?)Conversion<DateTime?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfGuidGuid : Conversion<string?, Dictionary<Guid, Guid>?>
    {
        protected override Dictionary<Guid, Guid>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, string>>()?.ToDictionary(item => Conversion<string, Guid>.Convert((string)item.Key)!, item => Conversion<string, Guid>.Convert((string)item.Value)!);
        }
    }    
    internal class DictOfGuidGuidToDictOfObjectObject : Conversion<Dictionary<Guid, Guid>?, string?>
    {
        protected override string? Converter(Dictionary<Guid, Guid>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<Guid, string>.Convert(item.Key)!, item => (object)Conversion<Guid, string>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfGuidGuidNullable : Conversion<string?, Dictionary<Guid, Guid?>?>
    {
        protected override Dictionary<Guid, Guid?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, string>>()?.ToDictionary(item => Conversion<string, Guid>.Convert((string)item.Key)!, item => Conversion<string, Guid?>.Convert((string)item.Value));
        }
    }    
    internal class DictOfGuidGuidNullableToDictOfObjectObject : Conversion<Dictionary<Guid, Guid?>?, string?>
    {
        protected override string? Converter(Dictionary<Guid, Guid?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<Guid, string>.Convert(item.Key)!, item => (object?)Conversion<Guid?, string>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfGuidDecimal : Conversion<string?, Dictionary<Guid, decimal>?>
    {
        protected override Dictionary<Guid, decimal>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, long>>()?.ToDictionary(item => Conversion<string, Guid>.Convert((string)item.Key)!, item => Conversion<long, decimal>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfGuidDecimalToDictOfObjectObject : Conversion<Dictionary<Guid, decimal>?, string?>
    {
        protected override string? Converter(Dictionary<Guid, decimal>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<Guid, string>.Convert(item.Key)!, item => (object)Conversion<decimal, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfGuidDecimalNullable : Conversion<string?, Dictionary<Guid, decimal?>?>
    {
        protected override Dictionary<Guid, decimal?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, long?>>()?.ToDictionary(item => Conversion<string, Guid>.Convert((string)item.Key)!, item => Conversion<long?, decimal?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfGuidDecimalNullableToDictOfObjectObject : Conversion<Dictionary<Guid, decimal?>?, string?>
    {
        protected override string? Converter(Dictionary<Guid, decimal?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<Guid, string>.Convert(item.Key)!, item => (object?)Conversion<decimal?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfGuidCompressedString : Conversion<string?, Dictionary<Guid, CompressedString?>?>
    {
        protected override Dictionary<Guid, CompressedString?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<string, byte[]>>()?.ToDictionary(item => Conversion<string, Guid>.Convert((string)item.Key)!, item => Conversion<byte[], CompressedString?>.Convert((byte[])item.Value));
        }
    }    
    internal class DictOfGuidCompressedStringToDictOfObjectObject : Conversion<Dictionary<Guid, CompressedString?>?, string?>
    {
        protected override string? Converter(Dictionary<Guid, CompressedString?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<Guid, string>.Convert(item.Key)!, item => (object?)Conversion<CompressedString, byte[]>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDecimalBool : Conversion<string?, Dictionary<decimal, bool>?>
    {
        protected override Dictionary<decimal, bool>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, bool>>()?.ToDictionary(item => Conversion<long, decimal>.Convert((long)item.Key), item => Conversion<bool, bool>.Convert((bool)item.Value)!);
        }
    }    
    internal class DictOfDecimalBoolToDictOfObjectObject : Conversion<Dictionary<decimal, bool>?, string?>
    {
        protected override string? Converter(Dictionary<decimal, bool>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<decimal, long>.Convert(item.Key), item => (object)Conversion<bool, bool>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDecimalBoolNullable : Conversion<string?, Dictionary<decimal, bool?>?>
    {
        protected override Dictionary<decimal, bool?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, bool?>>()?.ToDictionary(item => Conversion<long, decimal>.Convert((long)item.Key), item => Conversion<bool?, bool?>.Convert((bool?)item.Value)!);
        }
    }    
    internal class DictOfDecimalBoolNullableToDictOfObjectObject : Conversion<Dictionary<decimal, bool?>?, string?>
    {
        protected override string? Converter(Dictionary<decimal, bool?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<decimal, long>.Convert(item.Key), item => (object?)Conversion<bool?, bool?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDecimalSbyte : Conversion<string?, Dictionary<decimal, sbyte>?>
    {
        protected override Dictionary<decimal, sbyte>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long>>()?.ToDictionary(item => Conversion<long, decimal>.Convert((long)item.Key), item => Conversion<long, sbyte>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfDecimalSbyteToDictOfObjectObject : Conversion<Dictionary<decimal, sbyte>?, string?>
    {
        protected override string? Converter(Dictionary<decimal, sbyte>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<decimal, long>.Convert(item.Key), item => (object)Conversion<sbyte, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDecimalSbyteNullable : Conversion<string?, Dictionary<decimal, sbyte?>?>
    {
        protected override Dictionary<decimal, sbyte?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long?>>()?.ToDictionary(item => Conversion<long, decimal>.Convert((long)item.Key), item => Conversion<long?, sbyte?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfDecimalSbyteNullableToDictOfObjectObject : Conversion<Dictionary<decimal, sbyte?>?, string?>
    {
        protected override string? Converter(Dictionary<decimal, sbyte?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<decimal, long>.Convert(item.Key), item => (object?)Conversion<sbyte?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDecimalShort : Conversion<string?, Dictionary<decimal, short>?>
    {
        protected override Dictionary<decimal, short>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long>>()?.ToDictionary(item => Conversion<long, decimal>.Convert((long)item.Key), item => Conversion<long, short>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfDecimalShortToDictOfObjectObject : Conversion<Dictionary<decimal, short>?, string?>
    {
        protected override string? Converter(Dictionary<decimal, short>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<decimal, long>.Convert(item.Key), item => (object)Conversion<short, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDecimalShortNullable : Conversion<string?, Dictionary<decimal, short?>?>
    {
        protected override Dictionary<decimal, short?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long?>>()?.ToDictionary(item => Conversion<long, decimal>.Convert((long)item.Key), item => Conversion<long?, short?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfDecimalShortNullableToDictOfObjectObject : Conversion<Dictionary<decimal, short?>?, string?>
    {
        protected override string? Converter(Dictionary<decimal, short?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<decimal, long>.Convert(item.Key), item => (object?)Conversion<short?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDecimalInt : Conversion<string?, Dictionary<decimal, int>?>
    {
        protected override Dictionary<decimal, int>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long>>()?.ToDictionary(item => Conversion<long, decimal>.Convert((long)item.Key), item => Conversion<long, int>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfDecimalIntToDictOfObjectObject : Conversion<Dictionary<decimal, int>?, string?>
    {
        protected override string? Converter(Dictionary<decimal, int>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<decimal, long>.Convert(item.Key), item => (object)Conversion<int, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDecimalIntNullable : Conversion<string?, Dictionary<decimal, int?>?>
    {
        protected override Dictionary<decimal, int?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long?>>()?.ToDictionary(item => Conversion<long, decimal>.Convert((long)item.Key), item => Conversion<long?, int?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfDecimalIntNullableToDictOfObjectObject : Conversion<Dictionary<decimal, int?>?, string?>
    {
        protected override string? Converter(Dictionary<decimal, int?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<decimal, long>.Convert(item.Key), item => (object?)Conversion<int?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDecimalLong : Conversion<string?, Dictionary<decimal, long>?>
    {
        protected override Dictionary<decimal, long>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long>>()?.ToDictionary(item => Conversion<long, decimal>.Convert((long)item.Key), item => Conversion<long, long>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfDecimalLongToDictOfObjectObject : Conversion<Dictionary<decimal, long>?, string?>
    {
        protected override string? Converter(Dictionary<decimal, long>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<decimal, long>.Convert(item.Key), item => (object)Conversion<long, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDecimalLongNullable : Conversion<string?, Dictionary<decimal, long?>?>
    {
        protected override Dictionary<decimal, long?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long?>>()?.ToDictionary(item => Conversion<long, decimal>.Convert((long)item.Key), item => Conversion<long?, long?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfDecimalLongNullableToDictOfObjectObject : Conversion<Dictionary<decimal, long?>?, string?>
    {
        protected override string? Converter(Dictionary<decimal, long?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<decimal, long>.Convert(item.Key), item => (object?)Conversion<long?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDecimalFloat : Conversion<string?, Dictionary<decimal, float>?>
    {
        protected override Dictionary<decimal, float>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, double>>()?.ToDictionary(item => Conversion<long, decimal>.Convert((long)item.Key), item => Conversion<double, float>.Convert((double)item.Value)!);
        }
    }    
    internal class DictOfDecimalFloatToDictOfObjectObject : Conversion<Dictionary<decimal, float>?, string?>
    {
        protected override string? Converter(Dictionary<decimal, float>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<decimal, long>.Convert(item.Key), item => (object)Conversion<float, double>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDecimalFloatNullable : Conversion<string?, Dictionary<decimal, float?>?>
    {
        protected override Dictionary<decimal, float?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, double?>>()?.ToDictionary(item => Conversion<long, decimal>.Convert((long)item.Key), item => Conversion<double?, float?>.Convert((double?)item.Value)!);
        }
    }    
    internal class DictOfDecimalFloatNullableToDictOfObjectObject : Conversion<Dictionary<decimal, float?>?, string?>
    {
        protected override string? Converter(Dictionary<decimal, float?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<decimal, long>.Convert(item.Key), item => (object?)Conversion<float?, double?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDecimalDouble : Conversion<string?, Dictionary<decimal, double>?>
    {
        protected override Dictionary<decimal, double>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, double>>()?.ToDictionary(item => Conversion<long, decimal>.Convert((long)item.Key), item => Conversion<double, double>.Convert((double)item.Value)!);
        }
    }    
    internal class DictOfDecimalDoubleToDictOfObjectObject : Conversion<Dictionary<decimal, double>?, string?>
    {
        protected override string? Converter(Dictionary<decimal, double>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<decimal, long>.Convert(item.Key), item => (object)Conversion<double, double>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDecimalDoubleNullable : Conversion<string?, Dictionary<decimal, double?>?>
    {
        protected override Dictionary<decimal, double?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, double?>>()?.ToDictionary(item => Conversion<long, decimal>.Convert((long)item.Key), item => Conversion<double?, double?>.Convert((double?)item.Value)!);
        }
    }    
    internal class DictOfDecimalDoubleNullableToDictOfObjectObject : Conversion<Dictionary<decimal, double?>?, string?>
    {
        protected override string? Converter(Dictionary<decimal, double?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<decimal, long>.Convert(item.Key), item => (object?)Conversion<double?, double?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDecimalChar : Conversion<string?, Dictionary<decimal, char>?>
    {
        protected override Dictionary<decimal, char>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, string>>()?.ToDictionary(item => Conversion<long, decimal>.Convert((long)item.Key), item => Conversion<string, char>.Convert((string)item.Value)!);
        }
    }    
    internal class DictOfDecimalCharToDictOfObjectObject : Conversion<Dictionary<decimal, char>?, string?>
    {
        protected override string? Converter(Dictionary<decimal, char>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<decimal, long>.Convert(item.Key), item => (object)Conversion<char, string>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDecimalCharNullable : Conversion<string?, Dictionary<decimal, char?>?>
    {
        protected override Dictionary<decimal, char?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, string>>()?.ToDictionary(item => Conversion<long, decimal>.Convert((long)item.Key), item => Conversion<string, char?>.Convert((string)item.Value));
        }
    }    
    internal class DictOfDecimalCharNullableToDictOfObjectObject : Conversion<Dictionary<decimal, char?>?, string?>
    {
        protected override string? Converter(Dictionary<decimal, char?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<decimal, long>.Convert(item.Key), item => (object?)Conversion<char?, string>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDecimalString : Conversion<string?, Dictionary<decimal, string?>?>
    {
        protected override Dictionary<decimal, string?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, string>>()?.ToDictionary(item => Conversion<long, decimal>.Convert((long)item.Key), item => Conversion<string, string?>.Convert((string)item.Value));
        }
    }    
    internal class DictOfDecimalStringToDictOfObjectObject : Conversion<Dictionary<decimal, string?>?, string?>
    {
        protected override string? Converter(Dictionary<decimal, string?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<decimal, long>.Convert(item.Key), item => (object?)Conversion<string, string>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDecimalDateTime : Conversion<string?, Dictionary<decimal, DateTime>?>
    {
        protected override Dictionary<decimal, DateTime>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long>>()?.ToDictionary(item => Conversion<long, decimal>.Convert((long)item.Key), item => Conversion<long, DateTime>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfDecimalDateTimeToDictOfObjectObject : Conversion<Dictionary<decimal, DateTime>?, string?>
    {
        protected override string? Converter(Dictionary<decimal, DateTime>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<decimal, long>.Convert(item.Key), item => (object)Conversion<DateTime, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDecimalDateTimeNullable : Conversion<string?, Dictionary<decimal, DateTime?>?>
    {
        protected override Dictionary<decimal, DateTime?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long?>>()?.ToDictionary(item => Conversion<long, decimal>.Convert((long)item.Key), item => Conversion<long?, DateTime?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfDecimalDateTimeNullableToDictOfObjectObject : Conversion<Dictionary<decimal, DateTime?>?, string?>
    {
        protected override string? Converter(Dictionary<decimal, DateTime?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<decimal, long>.Convert(item.Key), item => (object?)Conversion<DateTime?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDecimalGuid : Conversion<string?, Dictionary<decimal, Guid>?>
    {
        protected override Dictionary<decimal, Guid>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, string>>()?.ToDictionary(item => Conversion<long, decimal>.Convert((long)item.Key), item => Conversion<string, Guid>.Convert((string)item.Value)!);
        }
    }    
    internal class DictOfDecimalGuidToDictOfObjectObject : Conversion<Dictionary<decimal, Guid>?, string?>
    {
        protected override string? Converter(Dictionary<decimal, Guid>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<decimal, long>.Convert(item.Key), item => (object)Conversion<Guid, string>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDecimalGuidNullable : Conversion<string?, Dictionary<decimal, Guid?>?>
    {
        protected override Dictionary<decimal, Guid?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, string>>()?.ToDictionary(item => Conversion<long, decimal>.Convert((long)item.Key), item => Conversion<string, Guid?>.Convert((string)item.Value));
        }
    }    
    internal class DictOfDecimalGuidNullableToDictOfObjectObject : Conversion<Dictionary<decimal, Guid?>?, string?>
    {
        protected override string? Converter(Dictionary<decimal, Guid?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<decimal, long>.Convert(item.Key), item => (object?)Conversion<Guid?, string>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDecimalDecimal : Conversion<string?, Dictionary<decimal, decimal>?>
    {
        protected override Dictionary<decimal, decimal>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long>>()?.ToDictionary(item => Conversion<long, decimal>.Convert((long)item.Key), item => Conversion<long, decimal>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfDecimalDecimalToDictOfObjectObject : Conversion<Dictionary<decimal, decimal>?, string?>
    {
        protected override string? Converter(Dictionary<decimal, decimal>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<decimal, long>.Convert(item.Key), item => (object)Conversion<decimal, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDecimalDecimalNullable : Conversion<string?, Dictionary<decimal, decimal?>?>
    {
        protected override Dictionary<decimal, decimal?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, long?>>()?.ToDictionary(item => Conversion<long, decimal>.Convert((long)item.Key), item => Conversion<long?, decimal?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfDecimalDecimalNullableToDictOfObjectObject : Conversion<Dictionary<decimal, decimal?>?, string?>
    {
        protected override string? Converter(Dictionary<decimal, decimal?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<decimal, long>.Convert(item.Key), item => (object?)Conversion<decimal?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfDecimalCompressedString : Conversion<string?, Dictionary<decimal, CompressedString?>?>
    {
        protected override Dictionary<decimal, CompressedString?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<long, byte[]>>()?.ToDictionary(item => Conversion<long, decimal>.Convert((long)item.Key), item => Conversion<byte[], CompressedString?>.Convert((byte[])item.Value));
        }
    }    
    internal class DictOfDecimalCompressedStringToDictOfObjectObject : Conversion<Dictionary<decimal, CompressedString?>?, string?>
    {
        protected override string? Converter(Dictionary<decimal, CompressedString?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<decimal, long>.Convert(item.Key), item => (object?)Conversion<CompressedString, byte[]>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfCompressedStringBool : Conversion<string?, Dictionary<CompressedString, bool>?>
    {
        protected override Dictionary<CompressedString, bool>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<byte[], bool>>()?.ToDictionary(item => Conversion<byte[], CompressedString>.Convert((byte[])item.Key)!, item => Conversion<bool, bool>.Convert((bool)item.Value)!);
        }
    }    
    internal class DictOfCompressedStringBoolToDictOfObjectObject : Conversion<Dictionary<CompressedString, bool>?, string?>
    {
        protected override string? Converter(Dictionary<CompressedString, bool>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<CompressedString, byte[]>.Convert(item.Key)!, item => (object)Conversion<bool, bool>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfCompressedStringBoolNullable : Conversion<string?, Dictionary<CompressedString, bool?>?>
    {
        protected override Dictionary<CompressedString, bool?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<byte[], bool?>>()?.ToDictionary(item => Conversion<byte[], CompressedString>.Convert((byte[])item.Key)!, item => Conversion<bool?, bool?>.Convert((bool?)item.Value)!);
        }
    }    
    internal class DictOfCompressedStringBoolNullableToDictOfObjectObject : Conversion<Dictionary<CompressedString, bool?>?, string?>
    {
        protected override string? Converter(Dictionary<CompressedString, bool?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<CompressedString, byte[]>.Convert(item.Key)!, item => (object?)Conversion<bool?, bool?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfCompressedStringSbyte : Conversion<string?, Dictionary<CompressedString, sbyte>?>
    {
        protected override Dictionary<CompressedString, sbyte>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<byte[], long>>()?.ToDictionary(item => Conversion<byte[], CompressedString>.Convert((byte[])item.Key)!, item => Conversion<long, sbyte>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfCompressedStringSbyteToDictOfObjectObject : Conversion<Dictionary<CompressedString, sbyte>?, string?>
    {
        protected override string? Converter(Dictionary<CompressedString, sbyte>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<CompressedString, byte[]>.Convert(item.Key)!, item => (object)Conversion<sbyte, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfCompressedStringSbyteNullable : Conversion<string?, Dictionary<CompressedString, sbyte?>?>
    {
        protected override Dictionary<CompressedString, sbyte?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<byte[], long?>>()?.ToDictionary(item => Conversion<byte[], CompressedString>.Convert((byte[])item.Key)!, item => Conversion<long?, sbyte?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfCompressedStringSbyteNullableToDictOfObjectObject : Conversion<Dictionary<CompressedString, sbyte?>?, string?>
    {
        protected override string? Converter(Dictionary<CompressedString, sbyte?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<CompressedString, byte[]>.Convert(item.Key)!, item => (object?)Conversion<sbyte?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfCompressedStringShort : Conversion<string?, Dictionary<CompressedString, short>?>
    {
        protected override Dictionary<CompressedString, short>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<byte[], long>>()?.ToDictionary(item => Conversion<byte[], CompressedString>.Convert((byte[])item.Key)!, item => Conversion<long, short>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfCompressedStringShortToDictOfObjectObject : Conversion<Dictionary<CompressedString, short>?, string?>
    {
        protected override string? Converter(Dictionary<CompressedString, short>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<CompressedString, byte[]>.Convert(item.Key)!, item => (object)Conversion<short, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfCompressedStringShortNullable : Conversion<string?, Dictionary<CompressedString, short?>?>
    {
        protected override Dictionary<CompressedString, short?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<byte[], long?>>()?.ToDictionary(item => Conversion<byte[], CompressedString>.Convert((byte[])item.Key)!, item => Conversion<long?, short?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfCompressedStringShortNullableToDictOfObjectObject : Conversion<Dictionary<CompressedString, short?>?, string?>
    {
        protected override string? Converter(Dictionary<CompressedString, short?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<CompressedString, byte[]>.Convert(item.Key)!, item => (object?)Conversion<short?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfCompressedStringInt : Conversion<string?, Dictionary<CompressedString, int>?>
    {
        protected override Dictionary<CompressedString, int>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<byte[], long>>()?.ToDictionary(item => Conversion<byte[], CompressedString>.Convert((byte[])item.Key)!, item => Conversion<long, int>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfCompressedStringIntToDictOfObjectObject : Conversion<Dictionary<CompressedString, int>?, string?>
    {
        protected override string? Converter(Dictionary<CompressedString, int>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<CompressedString, byte[]>.Convert(item.Key)!, item => (object)Conversion<int, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfCompressedStringIntNullable : Conversion<string?, Dictionary<CompressedString, int?>?>
    {
        protected override Dictionary<CompressedString, int?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<byte[], long?>>()?.ToDictionary(item => Conversion<byte[], CompressedString>.Convert((byte[])item.Key)!, item => Conversion<long?, int?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfCompressedStringIntNullableToDictOfObjectObject : Conversion<Dictionary<CompressedString, int?>?, string?>
    {
        protected override string? Converter(Dictionary<CompressedString, int?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<CompressedString, byte[]>.Convert(item.Key)!, item => (object?)Conversion<int?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfCompressedStringLong : Conversion<string?, Dictionary<CompressedString, long>?>
    {
        protected override Dictionary<CompressedString, long>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<byte[], long>>()?.ToDictionary(item => Conversion<byte[], CompressedString>.Convert((byte[])item.Key)!, item => Conversion<long, long>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfCompressedStringLongToDictOfObjectObject : Conversion<Dictionary<CompressedString, long>?, string?>
    {
        protected override string? Converter(Dictionary<CompressedString, long>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<CompressedString, byte[]>.Convert(item.Key)!, item => (object)Conversion<long, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfCompressedStringLongNullable : Conversion<string?, Dictionary<CompressedString, long?>?>
    {
        protected override Dictionary<CompressedString, long?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<byte[], long?>>()?.ToDictionary(item => Conversion<byte[], CompressedString>.Convert((byte[])item.Key)!, item => Conversion<long?, long?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfCompressedStringLongNullableToDictOfObjectObject : Conversion<Dictionary<CompressedString, long?>?, string?>
    {
        protected override string? Converter(Dictionary<CompressedString, long?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<CompressedString, byte[]>.Convert(item.Key)!, item => (object?)Conversion<long?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfCompressedStringFloat : Conversion<string?, Dictionary<CompressedString, float>?>
    {
        protected override Dictionary<CompressedString, float>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<byte[], double>>()?.ToDictionary(item => Conversion<byte[], CompressedString>.Convert((byte[])item.Key)!, item => Conversion<double, float>.Convert((double)item.Value)!);
        }
    }    
    internal class DictOfCompressedStringFloatToDictOfObjectObject : Conversion<Dictionary<CompressedString, float>?, string?>
    {
        protected override string? Converter(Dictionary<CompressedString, float>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<CompressedString, byte[]>.Convert(item.Key)!, item => (object)Conversion<float, double>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfCompressedStringFloatNullable : Conversion<string?, Dictionary<CompressedString, float?>?>
    {
        protected override Dictionary<CompressedString, float?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<byte[], double?>>()?.ToDictionary(item => Conversion<byte[], CompressedString>.Convert((byte[])item.Key)!, item => Conversion<double?, float?>.Convert((double?)item.Value)!);
        }
    }    
    internal class DictOfCompressedStringFloatNullableToDictOfObjectObject : Conversion<Dictionary<CompressedString, float?>?, string?>
    {
        protected override string? Converter(Dictionary<CompressedString, float?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<CompressedString, byte[]>.Convert(item.Key)!, item => (object?)Conversion<float?, double?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfCompressedStringDouble : Conversion<string?, Dictionary<CompressedString, double>?>
    {
        protected override Dictionary<CompressedString, double>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<byte[], double>>()?.ToDictionary(item => Conversion<byte[], CompressedString>.Convert((byte[])item.Key)!, item => Conversion<double, double>.Convert((double)item.Value)!);
        }
    }    
    internal class DictOfCompressedStringDoubleToDictOfObjectObject : Conversion<Dictionary<CompressedString, double>?, string?>
    {
        protected override string? Converter(Dictionary<CompressedString, double>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<CompressedString, byte[]>.Convert(item.Key)!, item => (object)Conversion<double, double>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfCompressedStringDoubleNullable : Conversion<string?, Dictionary<CompressedString, double?>?>
    {
        protected override Dictionary<CompressedString, double?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<byte[], double?>>()?.ToDictionary(item => Conversion<byte[], CompressedString>.Convert((byte[])item.Key)!, item => Conversion<double?, double?>.Convert((double?)item.Value)!);
        }
    }    
    internal class DictOfCompressedStringDoubleNullableToDictOfObjectObject : Conversion<Dictionary<CompressedString, double?>?, string?>
    {
        protected override string? Converter(Dictionary<CompressedString, double?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<CompressedString, byte[]>.Convert(item.Key)!, item => (object?)Conversion<double?, double?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfCompressedStringChar : Conversion<string?, Dictionary<CompressedString, char>?>
    {
        protected override Dictionary<CompressedString, char>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<byte[], string>>()?.ToDictionary(item => Conversion<byte[], CompressedString>.Convert((byte[])item.Key)!, item => Conversion<string, char>.Convert((string)item.Value)!);
        }
    }    
    internal class DictOfCompressedStringCharToDictOfObjectObject : Conversion<Dictionary<CompressedString, char>?, string?>
    {
        protected override string? Converter(Dictionary<CompressedString, char>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<CompressedString, byte[]>.Convert(item.Key)!, item => (object)Conversion<char, string>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfCompressedStringCharNullable : Conversion<string?, Dictionary<CompressedString, char?>?>
    {
        protected override Dictionary<CompressedString, char?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<byte[], string>>()?.ToDictionary(item => Conversion<byte[], CompressedString>.Convert((byte[])item.Key)!, item => Conversion<string, char?>.Convert((string)item.Value));
        }
    }    
    internal class DictOfCompressedStringCharNullableToDictOfObjectObject : Conversion<Dictionary<CompressedString, char?>?, string?>
    {
        protected override string? Converter(Dictionary<CompressedString, char?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<CompressedString, byte[]>.Convert(item.Key)!, item => (object?)Conversion<char?, string>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfCompressedStringString : Conversion<string?, Dictionary<CompressedString, string?>?>
    {
        protected override Dictionary<CompressedString, string?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<byte[], string>>()?.ToDictionary(item => Conversion<byte[], CompressedString>.Convert((byte[])item.Key)!, item => Conversion<string, string?>.Convert((string)item.Value));
        }
    }    
    internal class DictOfCompressedStringStringToDictOfObjectObject : Conversion<Dictionary<CompressedString, string?>?, string?>
    {
        protected override string? Converter(Dictionary<CompressedString, string?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<CompressedString, byte[]>.Convert(item.Key)!, item => (object?)Conversion<string, string>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfCompressedStringDateTime : Conversion<string?, Dictionary<CompressedString, DateTime>?>
    {
        protected override Dictionary<CompressedString, DateTime>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<byte[], long>>()?.ToDictionary(item => Conversion<byte[], CompressedString>.Convert((byte[])item.Key)!, item => Conversion<long, DateTime>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfCompressedStringDateTimeToDictOfObjectObject : Conversion<Dictionary<CompressedString, DateTime>?, string?>
    {
        protected override string? Converter(Dictionary<CompressedString, DateTime>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<CompressedString, byte[]>.Convert(item.Key)!, item => (object)Conversion<DateTime, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfCompressedStringDateTimeNullable : Conversion<string?, Dictionary<CompressedString, DateTime?>?>
    {
        protected override Dictionary<CompressedString, DateTime?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<byte[], long?>>()?.ToDictionary(item => Conversion<byte[], CompressedString>.Convert((byte[])item.Key)!, item => Conversion<long?, DateTime?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfCompressedStringDateTimeNullableToDictOfObjectObject : Conversion<Dictionary<CompressedString, DateTime?>?, string?>
    {
        protected override string? Converter(Dictionary<CompressedString, DateTime?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<CompressedString, byte[]>.Convert(item.Key)!, item => (object?)Conversion<DateTime?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfCompressedStringGuid : Conversion<string?, Dictionary<CompressedString, Guid>?>
    {
        protected override Dictionary<CompressedString, Guid>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<byte[], string>>()?.ToDictionary(item => Conversion<byte[], CompressedString>.Convert((byte[])item.Key)!, item => Conversion<string, Guid>.Convert((string)item.Value)!);
        }
    }    
    internal class DictOfCompressedStringGuidToDictOfObjectObject : Conversion<Dictionary<CompressedString, Guid>?, string?>
    {
        protected override string? Converter(Dictionary<CompressedString, Guid>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<CompressedString, byte[]>.Convert(item.Key)!, item => (object)Conversion<Guid, string>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfCompressedStringGuidNullable : Conversion<string?, Dictionary<CompressedString, Guid?>?>
    {
        protected override Dictionary<CompressedString, Guid?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<byte[], string>>()?.ToDictionary(item => Conversion<byte[], CompressedString>.Convert((byte[])item.Key)!, item => Conversion<string, Guid?>.Convert((string)item.Value));
        }
    }    
    internal class DictOfCompressedStringGuidNullableToDictOfObjectObject : Conversion<Dictionary<CompressedString, Guid?>?, string?>
    {
        protected override string? Converter(Dictionary<CompressedString, Guid?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<CompressedString, byte[]>.Convert(item.Key)!, item => (object?)Conversion<Guid?, string>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfCompressedStringDecimal : Conversion<string?, Dictionary<CompressedString, decimal>?>
    {
        protected override Dictionary<CompressedString, decimal>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<byte[], long>>()?.ToDictionary(item => Conversion<byte[], CompressedString>.Convert((byte[])item.Key)!, item => Conversion<long, decimal>.Convert((long)item.Value)!);
        }
    }    
    internal class DictOfCompressedStringDecimalToDictOfObjectObject : Conversion<Dictionary<CompressedString, decimal>?, string?>
    {
        protected override string? Converter(Dictionary<CompressedString, decimal>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<CompressedString, byte[]>.Convert(item.Key)!, item => (object)Conversion<decimal, long>.Convert(item.Value)!).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfCompressedStringDecimalNullable : Conversion<string?, Dictionary<CompressedString, decimal?>?>
    {
        protected override Dictionary<CompressedString, decimal?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<byte[], long?>>()?.ToDictionary(item => Conversion<byte[], CompressedString>.Convert((byte[])item.Key)!, item => Conversion<long?, decimal?>.Convert((long?)item.Value)!);
        }
    }    
    internal class DictOfCompressedStringDecimalNullableToDictOfObjectObject : Conversion<Dictionary<CompressedString, decimal?>?, string?>
    {
        protected override string? Converter(Dictionary<CompressedString, decimal?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<CompressedString, byte[]>.Convert(item.Key)!, item => (object?)Conversion<decimal?, long?>.Convert(item.Value)).ToJson();
        }
    }    
    internal class DictOfObjectObjectToDictOfCompressedStringCompressedString : Conversion<string?, Dictionary<CompressedString, CompressedString?>?>
    {
        protected override Dictionary<CompressedString, CompressedString?>? Converter(string? value)
        {
            if (value is null)
                return null;

            return value.FromJson<Dictionary<byte[], byte[]>>()?.ToDictionary(item => Conversion<byte[], CompressedString>.Convert((byte[])item.Key)!, item => Conversion<byte[], CompressedString?>.Convert((byte[])item.Value));
        }
    }    
    internal class DictOfCompressedStringCompressedStringToDictOfObjectObject : Conversion<Dictionary<CompressedString, CompressedString?>?, string?>
    {
        protected override string? Converter(Dictionary<CompressedString, CompressedString?>? value)
        {
            if (value is null)
                return null;

            return value.ToDictionary(item => (object)Conversion<CompressedString, byte[]>.Convert(item.Key)!, item => (object?)Conversion<CompressedString, byte[]>.Convert(item.Value)).ToJson();
        }
    }    
   

    #endregion
}
