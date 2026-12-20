// ignore: unused_import
import 'package:intl/intl.dart' as intl;

import 'app_localizations.dart';

// ignore_for_file: type=lint

/// The translations for English (`en`).
class AppLocalizationsEn extends AppLocalizations {
  AppLocalizationsEn([String locale = 'en']) : super(locale);

  @override
  String get appTitle => 'Dokan';

  @override
  String get languageName => 'English';

  @override
  String get switchToOtherLanguage => 'বাংলা';

  @override
  String get signIn => 'Sign in';

  @override
  String get signInHint => 'Use the shop code your administrator gave you.';

  @override
  String get shopCode => 'Shop code';

  @override
  String get emailOrUserName => 'Email or user name';

  @override
  String get password => 'Password';

  @override
  String get enterShopCode => 'Enter your shop code';

  @override
  String get enterEmailOrUserName => 'Enter your email or user name';

  @override
  String get enterPassword => 'Enter your password';

  @override
  String get useDemoAccount => 'Use demo account';

  @override
  String get change => 'Change';

  @override
  String get tabHome => 'Home';

  @override
  String get tabShop => 'Shop';

  @override
  String get tabProfile => 'Profile';

  @override
  String get goodMorning => 'Good morning';

  @override
  String get goodAfternoon => 'Good afternoon';

  @override
  String get goodEvening => 'Good evening';

  @override
  String get switchBranch => 'Switch branch';

  @override
  String get switchAction => 'Switch';

  @override
  String get noBranchSelected => 'No branch selected';

  @override
  String nowWorkingIn(String branch) {
    return 'Now working in $branch';
  }

  @override
  String get defaultLabel => 'Default';

  @override
  String get branches => 'Branches';

  @override
  String get warehouses => 'Warehouses';

  @override
  String get yourAccess => 'Your access';

  @override
  String get allBranches => 'All branches';

  @override
  String permissionsCount(int count) {
    return '$count permissions';
  }

  @override
  String itemsCount(int count) {
    return '$count items';
  }

  @override
  String get searchProducts => 'Search products';

  @override
  String get all => 'All';

  @override
  String get nothingHereYet => 'Nothing here yet.';

  @override
  String get inStoreOnly => 'In store only';

  @override
  String get options => 'Options';

  @override
  String get about => 'About';

  @override
  String get itemCode => 'Item code';

  @override
  String get category => 'Category';

  @override
  String get priceSource => 'Price source';

  @override
  String get priceSourceBranch => 'This branch';

  @override
  String get priceSourceVariant => 'Option price';

  @override
  String get priceSourceCatalog => 'Catalog';

  @override
  String savePercent(String percent) {
    return 'Save $percent%';
  }

  @override
  String perUnit(String unit) {
    return 'per $unit';
  }

  @override
  String get noBranchesYet => 'No branches yet.';

  @override
  String get noWarehousesInBranch => 'No warehouses in this branch.';

  @override
  String get profile => 'Profile';

  @override
  String get shop => 'Shop';

  @override
  String get activeBranch => 'Active branch';

  @override
  String get none => 'None';

  @override
  String get branchesAndWarehouses => 'Branches and warehouses';

  @override
  String branchesCount(int count) {
    String _temp0 = intl.Intl.pluralLogic(
      count,
      locale: localeName,
      other: '$count branches',
      one: '1 branch',
    );
    return '$_temp0';
  }

  @override
  String get roles => 'Roles';

  @override
  String get language => 'Language';

  @override
  String get signOut => 'Sign out';

  @override
  String get signOutQuestion => 'Sign out?';

  @override
  String get signOutWarning => 'You will need your password to sign back in.';

  @override
  String get cancel => 'Cancel';

  @override
  String get close => 'Close';

  @override
  String get userTypeStaff => 'Staff';

  @override
  String get userTypeCustomer => 'Customer';

  @override
  String get roleAccountOwner => 'Account Owner';

  @override
  String get roleAdmin => 'Administrator';

  @override
  String get roleBranchManager => 'Branch Manager';

  @override
  String get roleStaff => 'Staff';

  @override
  String get roleCustomer => 'Customer';

  @override
  String get errorCannotReachServer =>
      'No internet connection. Check your connection and try again.';

  @override
  String get errorServerTooSlow =>
      'The shop is taking longer than usual to open. Try again in a moment.';

  @override
  String get openingShop => 'Opening the shop…';

  @override
  String get retry => 'Try again';

  @override
  String get showingSavedCopy =>
      'Offline – showing what was saved on this phone';

  @override
  String notificationsNotRegistered(String reason) {
    return 'Could not register this phone for notifications: $reason';
  }

  @override
  String get ringSetupTitle => 'Make sure the phone rings';

  @override
  String get ringSetupHint =>
      'For an order to ring when the app is closed or the screen is off, the phone must allow these.';

  @override
  String get ringSetupTileHint => 'Ring with the app closed and the screen off';

  @override
  String get stepRegistered => 'This phone is registered for order alerts';

  @override
  String get stepNotifications => 'Notifications allowed';

  @override
  String get stepBattery => 'Battery: no restrictions on Dokan';

  @override
  String get stepBatteryHint =>
      'Battery saving stops closed apps from ringing. Choose \"Allow\" / \"Don\'t optimise\".';

  @override
  String get stepFullScreen => 'Full-screen alerts allowed';

  @override
  String get stepFullScreenHint =>
      'So a new order lights up a locked phone like a call. Switch on \"Allow full screen notifications\" for Dokan.';

  @override
  String get stepAutostart => 'Autostart allowed';

  @override
  String get stepAutostartHint =>
      'Xiaomi, Realme, Oppo, Vivo, Tecno, Infinix: find Dokan on the page that opens and switch it on.';

  @override
  String get stepRecents => 'Keep Dokan in recent apps';

  @override
  String get stepRecentsHint =>
      'Don\'t swipe it away. If your phone has a lock icon on recent apps, lock Dokan.';

  @override
  String get fix => 'Fix';

  @override
  String get open => 'Open';

  @override
  String get testRing => 'Test the ring';

  @override
  String get testRingHint =>
      'Plays your chosen sound at alarm volume. Turn the phone\'s alarm volume up if it is quiet.';

  @override
  String get placingOrder => 'Placing your order…';

  @override
  String get needAddressFirst => 'Add a delivery address to place the order';

  @override
  String get needPhoneFirst => 'Enter your mobile number to place the order';

  @override
  String get serverWakingHint =>
      'The shop is waking up – this can take up to a minute. Please keep the app open.';

  @override
  String get errorGeneric => 'Something went wrong';

  @override
  String get add => 'Add';

  @override
  String get addToCart => 'Add to cart';

  @override
  String get addedToCart => 'Added';

  @override
  String onlyLeft(String count) {
    return 'Only $count left';
  }

  @override
  String get outOfStock => 'Out of stock';

  @override
  String get viewCart => 'View cart';

  @override
  String get viewNotification => 'View';

  @override
  String cartItemsCount(int count) {
    String _temp0 = intl.Intl.pluralLogic(
      count,
      locale: localeName,
      other: '$count items',
      one: '1 item',
    );
    return '$_temp0';
  }

  @override
  String get cart => 'Cart';

  @override
  String get cartEmpty => 'Your basket is empty';

  @override
  String get cartEmptyHint => 'Everything you add will wait for you here.';

  @override
  String get startShopping => 'Start shopping';

  @override
  String youSave(String amount) {
    return 'You save $amount';
  }

  @override
  String addMoreForFreeDelivery(String amount) {
    return 'Add $amount more for free delivery';
  }

  @override
  String get freeDelivery => 'Free delivery';

  @override
  String get haveACoupon => 'Have a coupon?';

  @override
  String get couponCode => 'Coupon code';

  @override
  String get apply => 'Apply';

  @override
  String get remove => 'Remove';

  @override
  String get subtotal => 'Subtotal';

  @override
  String get discount => 'Discount';

  @override
  String get coupon => 'Coupon';

  @override
  String get tax => 'Tax';

  @override
  String get deliveryFee => 'Delivery charge';

  @override
  String get total => 'Total';

  @override
  String get checkout => 'Checkout';

  @override
  String get priceChangedNotice =>
      'Some prices changed since you added them. The totals shown are current.';

  @override
  String get fixCartFirst => 'Please review the items marked in your cart.';

  @override
  String get deliverTo => 'Deliver to';

  @override
  String get addAddress => 'Add address';

  @override
  String get newAddress => 'New address';

  @override
  String get editAddress => 'Edit address';

  @override
  String get addressLabel => 'Label';

  @override
  String get addressLabelHome => 'Home';

  @override
  String get addressLabelOffice => 'Office';

  @override
  String get recipientName => 'Recipient name';

  @override
  String get phone => 'Phone';

  @override
  String get addressLine => 'House, road, block';

  @override
  String get area => 'Area';

  @override
  String get city => 'City';

  @override
  String get saveAddress => 'Save address';

  @override
  String get requiredField => 'Required';

  @override
  String get payment => 'Payment';

  @override
  String get cashOnDelivery => 'Cash on delivery';

  @override
  String get cashOnDeliveryHint => 'Pay the rider when your order arrives.';

  @override
  String get payOnline => 'Pay online';

  @override
  String get payOnlineHint => 'bKash, card or bank - coming soon.';

  @override
  String get orderNotes => 'Notes for the shop (optional)';

  @override
  String get orderNotesHint => 'Ring the bell twice, leave at the gate...';

  @override
  String get placeOrder => 'Place order';

  @override
  String placeOrderFor(String amount) {
    return 'Place order · $amount';
  }

  @override
  String get orderPlaced => 'Order placed!';

  @override
  String orderPlacedThanks(String name) {
    return 'Thank you, $name. We are getting your order ready.';
  }

  @override
  String orderNumber(String number) {
    return 'Order $number';
  }

  @override
  String get trackOrder => 'Track order';

  @override
  String get continueShopping => 'Continue shopping';

  @override
  String get myOrders => 'My orders';

  @override
  String get noOrdersYet => 'No orders yet';

  @override
  String get noOrdersYetHint => 'Your orders will show up here.';

  @override
  String get orderDetails => 'Order details';

  @override
  String get items => 'Items';

  @override
  String get deliveryAddress => 'Delivery address';

  @override
  String get paidWith => 'Payment';

  @override
  String get paymentPending => 'Payment pending';

  @override
  String get paid => 'Paid';

  @override
  String get cancelOrder => 'Cancel order';

  @override
  String get cancelOrderQuestion => 'Cancel this order?';

  @override
  String get cancelOrderWarning =>
      'Your items go back on the shelf and nothing is charged.';

  @override
  String get keepOrder => 'Keep order';

  @override
  String get yesCancel => 'Yes, cancel';

  @override
  String get orderCancelled => 'Order cancelled';

  @override
  String cancelledReason(String reason) {
    return 'Reason: $reason';
  }

  @override
  String get rider => 'Rider';

  @override
  String get statusPending => 'Order placed';

  @override
  String get statusConfirmed => 'Confirmed';

  @override
  String get statusProcessing => 'Being packed';

  @override
  String get statusShipped => 'On the way';

  @override
  String get statusOutForDelivery => 'Out for delivery';

  @override
  String get statusDelivered => 'Delivered';

  @override
  String get statusCompleted => 'Completed';

  @override
  String get statusCancelled => 'Cancelled';

  @override
  String get statusReturned => 'Returned';

  @override
  String get shopOrders => 'Customer orders';

  @override
  String get openOrders => 'Open';

  @override
  String get allOrders => 'All';

  @override
  String get markConfirmed => 'Confirm order';

  @override
  String get markProcessing => 'Start packing';

  @override
  String get markShipped => 'Handed to rider';

  @override
  String get markOutForDelivery => 'Out for delivery';

  @override
  String get markDelivered => 'Delivered';

  @override
  String get markCompleted => 'Complete';

  @override
  String get customer => 'Customer';

  @override
  String get orderUpdated => 'Order updated';

  @override
  String quantityTimesPrice(String count, String price) {
    return '$count × $price';
  }

  @override
  String get today => 'Today';

  @override
  String get shopToday => 'The shop today';

  @override
  String get ordersToday => 'Orders today';

  @override
  String get salesToday => 'Sales today';

  @override
  String get awaitingConfirmation => 'Awaiting confirmation';

  @override
  String get outOnTheRoad => 'Out for delivery';

  @override
  String get last30Days => 'Last 30 days';

  @override
  String ordersCount(int count) {
    String _temp0 = intl.Intl.pluralLogic(
      count,
      locale: localeName,
      other: '$count orders',
      one: '1 order',
    );
    return '$_temp0';
  }

  @override
  String get averageOrder => 'Average order';

  @override
  String get topItems => 'Best sellers';

  @override
  String get stock => 'Stock';

  @override
  String get lowStock => 'Low stock';

  @override
  String get allStock => 'All';

  @override
  String inStock(String count) {
    return '$count in stock';
  }

  @override
  String reorderAt(String count) {
    return 'Reorder at $count';
  }

  @override
  String get adjustStock => 'Adjust stock';

  @override
  String get addStock => 'Add';

  @override
  String get removeStock => 'Remove';

  @override
  String get quantity => 'Quantity';

  @override
  String get reason => 'Reason';

  @override
  String get reasonHint => 'Counted, damaged, expired...';

  @override
  String reasonNewPurchase(String date) {
    return 'New purchase, $date';
  }

  @override
  String get reasonShopSold => 'Sold in shop';

  @override
  String get stockUpdated => 'Stock updated';

  @override
  String get noStockYet => 'No stock recorded yet';

  @override
  String get adjustItems => 'Adjust items';

  @override
  String get adjustItemsHint =>
      'Short on something? Out of it? Something extra from the note? Set what will actually be delivered.';

  @override
  String get customerNote => 'Customer note';

  @override
  String get customerNoteHint =>
      'The customer wrote this when ordering - check it before packing.';

  @override
  String get callCustomer => 'Call';

  @override
  String get addItem => 'Add item';

  @override
  String get searchToAdd => 'Search the shop';

  @override
  String get addedAtTodaysPrice => 'Added at today’s price';

  @override
  String get whatWasAgreed => 'What was agreed with the customer';

  @override
  String get whatWasAgreedHint => 'Called, short on rice, added sugar...';

  @override
  String get saveDelivery => 'Save delivery list';

  @override
  String get deliveryAdjusted => 'Delivery list saved';

  @override
  String get willBeRemoved => 'Will be removed';

  @override
  String get adjustedNotice =>
      'This order was adjusted by the shop. See the history below.';

  @override
  String get offersForYou => 'Offers for you';

  @override
  String get chooseSize => 'Choose a size';

  @override
  String get navHome => 'Home';

  @override
  String get navOrders => 'Orders';

  @override
  String get navOffers => 'Offers';

  @override
  String get navMore => 'More';

  @override
  String get offers => 'Offers';

  @override
  String get noOffersNow => 'No offers right now';

  @override
  String get noOffersNowHint =>
      'Check back soon - the shop puts things on offer often.';

  @override
  String codeCopied(String code) {
    return 'Code $code copied - paste it at checkout';
  }

  @override
  String get welcomeTitle => 'Welcome';

  @override
  String get welcomeHint =>
      'Enter the code of the shop you buy from. You only do this once.';

  @override
  String get openShop => 'Open shop';

  @override
  String get shopNotFound => 'No shop with that code';

  @override
  String get createAccount => 'Create account';

  @override
  String get signInOrCreate => 'Sign in or create an account';

  @override
  String get signInToOrder => 'Sign in to order';

  @override
  String get signInToOrderHint =>
      'Your basket is kept. Sign in or create an account to place the order.';

  @override
  String get signInToSeeOrders => 'Sign in to see your orders';

  @override
  String get signInToSeeOrdersHint =>
      'Your orders and their delivery status appear here once you have an account.';

  @override
  String get browsingAsGuest => 'You are browsing without an account';

  @override
  String get browsingAsGuestHint =>
      'Create one when you order - it takes a minute.';

  @override
  String get phoneOrEmail => 'Phone number or email';

  @override
  String get enterPhoneOrEmail => 'Enter your phone number or email';

  @override
  String get phoneEmailOrUserName => 'Phone, email or user name';

  @override
  String get fullName => 'Your name';

  @override
  String get enterYourName => 'Enter your name';

  @override
  String get passwordHint =>
      'At least 8 characters, with a letter and a number';

  @override
  String get newHere => 'New here?';

  @override
  String get haveAccount => 'Already have an account?';

  @override
  String get continueWithGoogle => 'Continue with Google';

  @override
  String get or => 'or';

  @override
  String get confirmEmail => 'Confirm your email';

  @override
  String codeSentTo(String target) {
    return 'We sent a 6-digit code to $target';
  }

  @override
  String get enterCode => 'Enter the code';

  @override
  String get verify => 'Verify';

  @override
  String get resendCode => 'Send again';

  @override
  String get codeSent => 'Code sent';

  @override
  String get emailConfirmed => 'Email confirmed';

  @override
  String get later => 'Later';

  @override
  String testCode(String code) {
    return 'Test build - your code is $code';
  }

  @override
  String welcomeBack(String name) {
    return 'Welcome back, $name';
  }

  @override
  String get accountCreated => 'Account created';

  @override
  String get team => 'Team';

  @override
  String get teamHint => 'People who work in the shop and what they may do.';

  @override
  String get addTeamMember => 'Add team member';

  @override
  String get noTeamYet => 'No team members yet';

  @override
  String get noTeamYetHint =>
      'Add the people who take orders and manage stock.';

  @override
  String get userName => 'User name';

  @override
  String get enterUserName => 'Enter a user name';

  @override
  String get role => 'Role';

  @override
  String get chooseRole => 'Choose a role';

  @override
  String get homeBranch => 'Home branch';

  @override
  String get everyBranch => 'Every branch';

  @override
  String teamMemberAdded(String name) {
    return '$name added';
  }

  @override
  String get inactive => 'Inactive';

  @override
  String get email => 'Email';

  @override
  String get guest => 'Guest';

  @override
  String get personName => 'Name';

  @override
  String get yourMobileNumber => 'Your mobile number';

  @override
  String get mobileNumberHint =>
      'The shop calls this number about your order. Asked once.';

  @override
  String get enterMobileNumber => 'Enter your mobile number';

  @override
  String get mobileNumberSaved => 'Mobile number saved';

  @override
  String waitingToConfirm(int count) {
    return '$count waiting for confirmation';
  }

  @override
  String get nothingWaiting => 'Nothing waiting';

  @override
  String get due => 'Due';

  @override
  String dueAmount(String amount) {
    return 'Due $amount';
  }

  @override
  String get moneyDue => 'Money due';

  @override
  String get paymentDue => 'Payment due - paid later';

  @override
  String get cashCollectedQuestion => 'Was the cash collected?';

  @override
  String get cashCollectedHint =>
      'If the customer pays later, the order stays on the Due list until you mark it paid.';

  @override
  String get collected => 'Collected';

  @override
  String get payLater => 'Pay later';

  @override
  String get markPaid => 'Mark as paid';

  @override
  String get markedPaid => 'Marked as paid';

  @override
  String get currentOffers => 'Current offers';

  @override
  String get reducedPrices => 'Reduced prices';

  @override
  String endsOn(String date) {
    return 'Ends $date';
  }

  @override
  String get off => 'off';

  @override
  String get partlyPaid => 'Partly paid';

  @override
  String paidOf(String paid, String total) {
    return 'Paid $paid of $total';
  }

  @override
  String get recordPayment => 'Record payment';

  @override
  String get amountReceived => 'Amount received';

  @override
  String get allOfIt => 'All of it';

  @override
  String get nothingNow => 'Nothing now';

  @override
  String get paymentRecorded => 'Payment recorded';

  @override
  String get handingOver => 'Handing over';

  @override
  String get anythingBack => 'Did anything come back?';

  @override
  String get anythingBackHint =>
      'Set how much of each item the customer did not keep.';

  @override
  String get cameBack => 'came back';

  @override
  String get kept => 'kept';

  @override
  String newTotalAbout(String amount) {
    return 'New total about $amount';
  }

  @override
  String get cashCollectedNow => 'Cash collected now';

  @override
  String get confirmDelivery => 'Confirm delivery';

  @override
  String get itemsCameBack => 'Items came back';

  @override
  String get returnRecorded => 'Return recorded';

  @override
  String get returnReasonHint => 'Why - did not want it, wrong size...';

  @override
  String get everythingBack =>
      'Everything came back - the order becomes a return.';

  @override
  String get payOnlineSoon => 'Coming soon';

  @override
  String get refundNote => 'The customer is owed a refund - see the history.';

  @override
  String get shopSetup => 'Shop setup';

  @override
  String get shopSetupHint => 'Categories, items, stock and prices.';

  @override
  String get gettingStarted => 'Getting started';

  @override
  String get stepCategories => 'Add categories';

  @override
  String get stepUnits => 'Add units';

  @override
  String get stepItems => 'Add items';

  @override
  String get stepStock => 'Enter opening stock';

  @override
  String get stepDone => 'Done';

  @override
  String get categories => 'Categories';

  @override
  String get brandsAndUnits => 'Brands & units';

  @override
  String get brands => 'Brands';

  @override
  String get units => 'Units';

  @override
  String get uploadItems => 'Upload items (Excel)';

  @override
  String get uploadItemsHint =>
      'Fill one sheet for the whole shelf - items, categories, stock.';

  @override
  String get todaysPrices => 'Today\'s prices (Excel)';

  @override
  String get todaysPricesHint =>
      'Download, change the prices that moved, upload. Every morning.';

  @override
  String get openingStock => 'Opening stock';

  @override
  String get openingStockHint => 'What is on the shelf today, counted once.';

  @override
  String get addCategory => 'Add category';

  @override
  String get editCategory => 'Edit category';

  @override
  String get parentCategory => 'Parent category';

  @override
  String get noParent => 'None (top level)';

  @override
  String get imageUrl => 'Picture link';

  @override
  String get addBrand => 'Add brand';

  @override
  String get addUnit => 'Add unit';

  @override
  String get shortName => 'Short name';

  @override
  String get decimalPlaces => 'Decimals';

  @override
  String get decimalsHint => '0 for pieces, 3 for kg / litre';

  @override
  String get newItem => 'New item';

  @override
  String get editItem => 'Edit item';

  @override
  String get searchItems => 'Search items';

  @override
  String get scanBarcode => 'Scan barcode';

  @override
  String get scanHint => 'Point the camera at the barcode';

  @override
  String get typeTheNumber => 'Type the number';

  @override
  String get barcode => 'Barcode';

  @override
  String get itemCodeLabel => 'Item code';

  @override
  String get itemCodeHint => 'Issued by the shop, cannot be changed';

  @override
  String get brand => 'Brand';

  @override
  String get unit => 'Unit';

  @override
  String get noBrand => 'No brand';

  @override
  String get purchasePrice => 'Purchase price';

  @override
  String get sellingPrice => 'Selling price';

  @override
  String get mrpLabel => 'MRP';

  @override
  String get taxPercent => 'Tax %';

  @override
  String get sellableOnline => 'Sell in the app';

  @override
  String get sellableOnlineHint =>
      'Off keeps it in the shop but hides it from customers.';

  @override
  String get reorderLevel => 'Low-stock level';

  @override
  String get activeItem => 'Active';

  @override
  String get openingQuantity => 'Opening quantity';

  @override
  String get openingQuantityHint =>
      'What is on the shelf now; goes into stock when you save.';

  @override
  String get itemSaved => 'Item saved';

  @override
  String get categorySaved => 'Category saved';

  @override
  String get brandSaved => 'Brand saved';

  @override
  String get unitSaved => 'Unit saved';

  @override
  String get priceHistory => 'Price history';

  @override
  String get noPriceChanges => 'No price changes yet';

  @override
  String get fromSheet => 'sheet';

  @override
  String get byHand => 'by hand';

  @override
  String get notFoundAddIt => 'No item has this barcode - add it?';

  @override
  String get isItOneOfThese => 'Is it one of these?';

  @override
  String scannedPackIs(String name) {
    return 'The pack reads: $name';
  }

  @override
  String get noneOfTheseNewItem => 'None of these - new item';

  @override
  String get withBarcode => 'Barcode added';

  @override
  String get noBarcodeYet => 'No barcode yet';

  @override
  String get draftFromReference =>
      'Filled in from the reference list - check before saving';

  @override
  String get downloadTemplate => 'Download the sheet';

  @override
  String get downloadPriceSheet => 'Download today\'s price sheet';

  @override
  String get chooseFile => 'Choose the filled sheet';

  @override
  String get uploading => 'Uploading…';

  @override
  String get sheetResult => 'Result';

  @override
  String get uploadItemsSteps =>
      '1. Download the sheet. 2. Fill one row per item in Excel or Google Sheets - the Help tab explains each column. 3. Upload it here. Rows with mistakes are listed; fix them and upload again.';

  @override
  String get pricesSteps =>
      '1. Download - it comes filled with every item and today\'s price. 2. Change only the prices that moved. 3. Upload. Untouched rows are skipped; every change is kept in the item\'s price history.';

  @override
  String get warehouse => 'Warehouse';

  @override
  String get addLine => 'Add a line';

  @override
  String get rate => 'Rate';

  @override
  String get postOpeningStock => 'Post opening stock';

  @override
  String get openingStockPosted => 'Opening stock posted';

  @override
  String get nothingToPost => 'Add at least one item';

  @override
  String get sheetShared => 'Sheet ready - save or share it';

  @override
  String rowsCreated(int count) {
    return '$count created';
  }

  @override
  String rowsUpdated(int count) {
    return '$count updated';
  }

  @override
  String rowsUnchanged(int count) {
    return '$count unchanged';
  }

  @override
  String rowsFailed(int count) {
    return '$count could not be read';
  }

  @override
  String stockLinesPosted(int count) {
    return '$count stock lines posted';
  }

  @override
  String rowLabel(int row) {
    return 'Row $row';
  }

  @override
  String countOf(int done, int total) {
    return '$done of $total';
  }

  @override
  String get save => 'Save';

  @override
  String get priceLabel => 'Price';

  @override
  String get nameEnglish => 'Name (English)';

  @override
  String get nameBangla => 'Name (Bangla)';

  @override
  String get shortNameBangla => 'Short name (Bangla)';

  @override
  String get suggestedName => 'Suggested - change it if it is not right';

  @override
  String get editBrand => 'Edit brand';

  @override
  String get editUnit => 'Edit unit';

  @override
  String get wholeUnits => 'whole';

  @override
  String get common => 'Common';

  @override
  String get commonCannotChange =>
      'Common to every shop - it cannot be changed here';

  @override
  String decimalsTag(int count) {
    return '$count decimals';
  }

  @override
  String get shownInApp => 'Shown in app';

  @override
  String get shownInAppHint => 'Customers can see and buy it.';

  @override
  String get hiddenFromApp => 'In store only';

  @override
  String get hiddenFromAppHint =>
      'Customers do not see it; the shop still sells it at the counter.';

  @override
  String get itemActive => 'Active';

  @override
  String get itemActiveHint => 'On the shelf and in stock lists.';

  @override
  String get itemInactive => 'Inactive';

  @override
  String get itemInactiveHint => 'Hidden everywhere until switched back on.';

  @override
  String get invoice => 'Invoice';

  @override
  String get printInvoice => 'Print';

  @override
  String get shareInvoice => 'Share';

  @override
  String get invoiceHint => 'Goes with the rider; the customer gets a copy.';

  @override
  String get invoiceReady => 'Invoice ready';

  @override
  String get emailInvoices => 'Email me my invoices';

  @override
  String emailInvoicesHint(String email) {
    return 'Sent to $email as a PDF when an order goes out';
  }

  @override
  String get emailInvoicesOn => 'Invoices will be emailed';

  @override
  String get emailInvoicesOff => 'Invoice email turned off';

  @override
  String get notifications => 'Notifications';

  @override
  String get notificationsStaffHint => 'A buzz the moment an order comes in';

  @override
  String get notificationsCustomerHint =>
      'Hear when your order is confirmed, on its way, delivered';

  @override
  String get notificationsOn => 'Notifications on';

  @override
  String get notificationsOff => 'Notifications off';

  @override
  String get notificationsBlocked =>
      'The phone is blocking notifications for this app - allow them in Settings';

  @override
  String get notificationsBlockedWeb =>
      'Notifications are blocked for this site. iPhone: Settings → Notifications → Dokan → Allow (the app must be added to the Home Screen). Computer: click the lock icon next to the address and set Notifications to Allow. Private/Incognito windows never allow them.';

  @override
  String get orderSound => 'New order sound';

  @override
  String get orderSoundHint =>
      'Plays the moment an order comes in, even with the app closed';

  @override
  String get orderSoundOff => 'Sound off';

  @override
  String get playSound => 'Play';

  @override
  String get useThisSound => 'Use this sound';

  @override
  String get soundAlarm => 'Loud alarm (for a busy counter)';

  @override
  String get soundChime => 'Bell chime';

  @override
  String get soundDoorbell => 'Doorbell';

  @override
  String get soundRegister => 'Cash register';

  @override
  String get soundVoiceEn => 'Voice - \"Please check new order\"';

  @override
  String get soundVoiceBn => 'Voice - \"নতুন অর্ডার এসেছে চেক করুন\"';

  @override
  String get soundOff => 'Off';

  @override
  String get filters => 'Filters';

  @override
  String get subCategories => 'Sub-categories';

  @override
  String get clearFilters => 'Clear';

  @override
  String get showProducts => 'Show products';

  @override
  String get categoryShown => 'Shown in shop';

  @override
  String get categoryHidden => 'Hidden from shop';

  @override
  String subCategoryCount(int count) {
    String _temp0 = intl.Intl.pluralLogic(
      count,
      locale: localeName,
      other: '$count sub-categories',
      one: '1 sub-category',
    );
    return '$_temp0';
  }

  @override
  String productsFound(int count) {
    String _temp0 = intl.Intl.pluralLogic(
      count,
      locale: localeName,
      other: '$count products',
      one: '1 product',
      zero: 'No products',
    );
    return '$_temp0';
  }

  @override
  String get searchBrands => 'Search brands';

  @override
  String showAllCount(int count) {
    return 'Show all $count';
  }

  @override
  String showProductsCount(int count) {
    return 'Show products ($count filters)';
  }

  @override
  String get itemPicture => 'Picture';

  @override
  String get takePhoto => 'Take photo';

  @override
  String get choosePicture => 'Choose picture';

  @override
  String get removePicture => 'Remove picture';

  @override
  String get pictureStored => 'Picture saved';

  @override
  String get comingSoon => 'Coming soon';

  @override
  String get callShop => 'Call the shop';

  @override
  String appVersion(String version) {
    return 'Version $version';
  }

  @override
  String updateReady(String version) {
    return 'Dokan $version is ready';
  }

  @override
  String updateYouHave(String version) {
    return 'You have $version';
  }

  @override
  String get updateRequired =>
      'This version no longer works with the shop. Please update to continue.';

  @override
  String get whatsNew => 'What\'s new';

  @override
  String get updateNow => 'Update now';

  @override
  String get install => 'Install';

  @override
  String downloading(String percent) {
    return 'Downloading… $percent%';
  }

  @override
  String get openingInstaller => 'Opening the installer…';

  @override
  String get updateFailed =>
      'Could not download the update. Check your connection and try again.';

  @override
  String get updateAvailable => 'Update available';

  @override
  String updateTo(String version) {
    return 'Update to $version';
  }

  @override
  String get appUpdate => 'App update';

  @override
  String get checkingForUpdate => 'Checking for updates…';

  @override
  String get upToDate => 'You have the latest version';

  @override
  String get ourShops => 'Our shops';

  @override
  String get findShops => 'Find a shop near you';

  @override
  String get nearMe => 'Near me';

  @override
  String shopsNearestFirst(String count) {
    return '$count shops · nearest first';
  }

  @override
  String shopsCount(String count) {
    return '$count shops';
  }

  @override
  String get shoppingHere => 'You\'re shopping here';

  @override
  String get shopHere => 'Shop here';

  @override
  String get directions => 'Directions';

  @override
  String get locationNotSet => 'Location not set yet';

  @override
  String kmAway(String distance) {
    return '$distance km away';
  }

  @override
  String metersAway(String distance) {
    return '$distance m away';
  }

  @override
  String get locationBlocked => 'Location is off - showing all shops';

  @override
  String get findingYou => 'Finding you…';

  @override
  String get setLocationOnMap => 'Set location on map';

  @override
  String get onTheMap => 'On the map';

  @override
  String get moveMapHint => 'Move the map to put the pin on your shop';

  @override
  String get imAtTheShop => 'I\'m at the shop';

  @override
  String get saveLocation => 'Save location';

  @override
  String get locationSaved => 'Shop location saved';

  @override
  String get scanInBox => 'Fit the barcode inside the box';

  @override
  String get scanHolding => 'Hold steady…';

  @override
  String get checkTheNumber =>
      'The last digit does not match this barcode - check the number. Press again to use it as typed.';

  @override
  String get typeToSearch => 'Type to search';

  @override
  String get nothingMatches => 'Nothing matches';

  @override
  String get askTheShop => 'Can\'t find an item? Ask the shop';

  @override
  String get askTheShopHint => 'They\'ll try to get it for you.';

  @override
  String get askItemName => 'What do you need?';

  @override
  String get askAnother => 'Ask for another';

  @override
  String get youAskedFor => 'You asked for';

  @override
  String get customerAskedFor => 'The customer asked for';

  @override
  String get requestWaiting => 'Waiting for the shop';

  @override
  String get requestAdded => 'Added';

  @override
  String get notAvailable => 'Not available';

  @override
  String get addToOrder => 'Add to order';

  @override
  String get pickTheItem => 'Pick the item';

  @override
  String get priceEach => 'Price each';

  @override
  String get changeItems => 'Change items';

  @override
  String get changeItemsHint =>
      'Add what you forgot or change the amounts. You can do this until the shop accepts the order.';

  @override
  String get saveChanges => 'Save changes';

  @override
  String get reopenOrder => 'Re-open order';

  @override
  String get orderReopened => 'Order re-opened';

  @override
  String get orderAgain => 'Order again';

  @override
  String get orderAgainAdded => 'Added to your cart';

  @override
  String orderAgainSkipped(String count) {
    return '$count item(s) are not available now';
  }

  @override
  String get newSale => 'New sale';

  @override
  String get scanOrSearch => 'Scan or search an item';

  @override
  String get saleEmpty => 'Scan a barcode or search to add the first item';

  @override
  String get walkInCustomer => 'Walk-in customer';

  @override
  String get changeCustomer => 'Change';

  @override
  String get findCustomer => 'Mobile number or name';

  @override
  String get orTypeNameAndMobile =>
      'Or type the name and mobile for the invoice';

  @override
  String get customerNameLabel => 'Name';

  @override
  String get mobileNumber => 'Mobile number';

  @override
  String get useTheseDetails => 'Use these details';

  @override
  String get noNameNeeded => 'Walk-in, no name';

  @override
  String completeSale(String amount) {
    return 'Complete sale · $amount';
  }

  @override
  String saleDone(String number) {
    return 'Sale $number done';
  }

  @override
  String get saleDoneHint => 'Paid in cash. Print or share the invoice.';

  @override
  String get nextSale => 'Next sale';

  @override
  String get noItemWithBarcode => 'No item with this barcode';

  @override
  String get counterSale => 'Counter sale';

  @override
  String get paidInCash => 'Paid in cash';

  @override
  String get clearSaleQuestion => 'Clear this sale?';

  @override
  String get clearSale => 'Clear';

  @override
  String get orderChangedByCustomer => 'The customer changed this order';

  @override
  String get checkingSources => 'Checking with every source…';

  @override
  String get checkFixFirst => 'Fix before saving';

  @override
  String get checkPleaseLook => 'Please check';

  @override
  String get checkLooksRight => 'Looks right';

  @override
  String checkVerified(int count) {
    final intl.NumberFormat countNumberFormat =
        intl.NumberFormat.decimalPattern(localeName);
    final String countString = countNumberFormat.format(count);

    String _temp0 = intl.Intl.pluralLogic(
      count,
      locale: localeName,
      other: 'Matches $countString sources',
      one: 'Matches 1 source',
    );
    return '$_temp0';
  }

  @override
  String get checkUnknownTitle => 'Nobody knows this barcode yet';

  @override
  String checkOrigin(String country) {
    return 'Barcode registered in $country';
  }

  @override
  String get checkRecheck => 'Check again';

  @override
  String get useThis => 'Use';

  @override
  String get checkBarcodeInvalid =>
      'The barcode\'s last digit doesn\'t fit - scan it again or check the number.';

  @override
  String get checkBarcodeStoreOnly =>
      'A code the shop printed itself - no other source knows it.';

  @override
  String checkBarcodeDuplicate(String item) {
    return 'This barcode is already on $item.';
  }

  @override
  String get checkUnknown =>
      'No list or product database knows this barcode - check the details by hand.';

  @override
  String checkSourcesDisagree(String names) {
    return 'The sources disagree - it is also called \"$names\".';
  }

  @override
  String checkReferenceDoubtful(String name) {
    return 'The reference list calls it \"$name\", but the other sources disagree.';
  }

  @override
  String checkSizeConflict(String sizes) {
    return 'The sources give different sizes: $sizes.';
  }

  @override
  String checkNameMismatch(String name) {
    return 'This barcode belongs to \"$name\".';
  }

  @override
  String checkSizeMismatch(String current, String name) {
    return 'The size looks wrong ($current). The pack is \"$name\".';
  }

  @override
  String checkSizeMissing(String name) {
    return 'Add the pack size: \"$name\".';
  }

  @override
  String checkBrandMissing(String brand) {
    return 'Brand: $brand.';
  }

  @override
  String checkBrandHint(String brand) {
    return 'The maker is $brand - add it as a brand to use it.';
  }

  @override
  String checkBrandMismatch(String brand, String current) {
    return 'The brand looks like $brand, not $current.';
  }

  @override
  String get checkPictureMissing => 'A picture of this pack is available.';

  @override
  String checkWhatSourcesSay(int count) {
    final intl.NumberFormat countNumberFormat =
        intl.NumberFormat.decimalPattern(localeName);
    final String countString = countNumberFormat.format(count);

    return 'What each source says ($countString)';
  }

  @override
  String get sourceReference => 'Reference list';

  @override
  String get sourceShops => 'Other Dokan shops';

  @override
  String draftFromSource(String source) {
    return 'Filled in from $source - check before saving';
  }

  @override
  String get updateCheckFailed => 'Couldn\'t check - no internet?';

  @override
  String get showMore => 'more';

  @override
  String get showLess => 'less';

  @override
  String get cashReceived => 'Cash received';

  @override
  String get changeToReturn => 'Change to give';

  @override
  String get shortBy => 'Still due';

  @override
  String get priceForThisSale => 'Price for this sale';

  @override
  String get saleNote => 'Note on the invoice (optional)';

  @override
  String requestsWaiting(int count) {
    return '$count waiting';
  }

  @override
  String get requestsClosed => 'This order can no longer be changed.';

  @override
  String get requestNeedsAnswer => 'Add it, or mark not available';
}
