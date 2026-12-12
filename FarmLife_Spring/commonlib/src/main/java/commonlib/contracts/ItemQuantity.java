package commonlib.contracts;

public record ItemQuantity(
        String itemCode,
        short quality,
        int quantity
) {
    public ItemQuantity(String itemCode, int quantity) {
        this(itemCode, (short) 100, quantity);
    }

    public static ItemQuantity anyQuality(String itemCode, int quantity) {
        return new ItemQuantity(itemCode, (short) -1, quantity);
    }
}
