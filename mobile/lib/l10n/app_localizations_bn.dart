// ignore: unused_import
import 'package:intl/intl.dart' as intl;

import 'app_localizations.dart';

// ignore_for_file: type=lint

/// The translations for Bengali Bangla (`bn`).
class AppLocalizationsBn extends AppLocalizations {
  AppLocalizationsBn([String locale = 'bn']) : super(locale);

  @override
  String get appTitle => 'দোকান';

  @override
  String get languageName => 'বাংলা';

  @override
  String get switchToOtherLanguage => 'English';

  @override
  String get signIn => 'সাইন ইন';

  @override
  String get signInHint => 'আপনার অ্যাডমিনের দেওয়া দোকানের কোড ব্যবহার করুন।';

  @override
  String get shopCode => 'দোকানের কোড';

  @override
  String get emailOrUserName => 'ইমেইল বা ব্যবহারকারীর নাম';

  @override
  String get password => 'পাসওয়ার্ড';

  @override
  String get enterShopCode => 'দোকানের কোড লিখুন';

  @override
  String get enterEmailOrUserName => 'ইমেইল বা ব্যবহারকারীর নাম লিখুন';

  @override
  String get enterPassword => 'পাসওয়ার্ড লিখুন';

  @override
  String get useDemoAccount => 'ডেমো অ্যাকাউন্ট ব্যবহার করুন';

  @override
  String get change => 'বদলান';

  @override
  String get tabHome => 'হোম';

  @override
  String get tabShop => 'দোকান';

  @override
  String get tabProfile => 'প্রোফাইল';

  @override
  String get goodMorning => 'সুপ্রভাত';

  @override
  String get goodAfternoon => 'শুভ অপরাহ্ন';

  @override
  String get goodEvening => 'শুভ সন্ধ্যা';

  @override
  String get switchBranch => 'শাখা বদলান';

  @override
  String get switchAction => 'বদলান';

  @override
  String get noBranchSelected => 'কোনো শাখা নির্বাচিত নেই';

  @override
  String nowWorkingIn(String branch) {
    return 'এখন $branch শাখায় কাজ করছেন';
  }

  @override
  String get defaultLabel => 'ডিফল্ট';

  @override
  String get branches => 'শাখা';

  @override
  String get warehouses => 'গুদাম';

  @override
  String get yourAccess => 'আপনার অ্যাক্সেস';

  @override
  String get allBranches => 'সব শাখা';

  @override
  String permissionsCount(int count) {
    return '$countটি অনুমতি';
  }

  @override
  String itemsCount(int count) {
    return '$countটি পণ্য';
  }

  @override
  String get searchProducts => 'পণ্য খুঁজুন';

  @override
  String get all => 'সব';

  @override
  String get nothingHereYet => 'এখনো কিছু নেই।';

  @override
  String get inStoreOnly => 'শুধু দোকানে';

  @override
  String get options => 'অপশন';

  @override
  String get about => 'বিবরণ';

  @override
  String get itemCode => 'পণ্যের কোড';

  @override
  String get category => 'ক্যাটাগরি';

  @override
  String get priceSource => 'মূল্যের উৎস';

  @override
  String get priceSourceBranch => 'এই শাখা';

  @override
  String get priceSourceVariant => 'অপশনের মূল্য';

  @override
  String get priceSourceCatalog => 'ক্যাটালগ';

  @override
  String savePercent(String percent) {
    return '$percent% সাশ্রয়';
  }

  @override
  String perUnit(String unit) {
    return 'প্রতি $unit';
  }

  @override
  String get noBranchesYet => 'এখনো কোনো শাখা নেই।';

  @override
  String get noWarehousesInBranch => 'এই শাখায় কোনো গুদাম নেই।';

  @override
  String get profile => 'প্রোফাইল';

  @override
  String get shop => 'দোকান';

  @override
  String get activeBranch => 'সক্রিয় শাখা';

  @override
  String get none => 'নেই';

  @override
  String get branchesAndWarehouses => 'শাখা ও গুদাম';

  @override
  String branchesCount(int count) {
    return '$countটি শাখা';
  }

  @override
  String get roles => 'ভূমিকা';

  @override
  String get language => 'ভাষা';

  @override
  String get signOut => 'সাইন আউট';

  @override
  String get signOutQuestion => 'সাইন আউট করবেন?';

  @override
  String get signOutWarning => 'আবার সাইন ইন করতে পাসওয়ার্ড লাগবে।';

  @override
  String get cancel => 'বাতিল';

  @override
  String get close => 'বন্ধ করুন';

  @override
  String get userTypeStaff => 'কর্মী';

  @override
  String get userTypeCustomer => 'ক্রেতা';

  @override
  String get roleAccountOwner => 'অ্যাকাউন্ট মালিক';

  @override
  String get roleAdmin => 'প্রশাসক';

  @override
  String get roleBranchManager => 'শাখা ব্যবস্থাপক';

  @override
  String get roleStaff => 'কর্মী';

  @override
  String get roleCustomer => 'ক্রেতা';

  @override
  String get errorCannotReachServer =>
      'ইন্টারনেট সংযোগ নেই। সংযোগ দেখে আবার চেষ্টা করুন।';

  @override
  String get errorServerTooSlow =>
      'দোকান খুলতে একটু বেশি সময় লাগছে। একটু পরে আবার চেষ্টা করুন।';

  @override
  String get openingShop => 'দোকান খুলছে…';

  @override
  String get retry => 'আবার চেষ্টা করুন';

  @override
  String get showingSavedCopy => 'অফলাইন – এই ফোনে সংরক্ষিত তথ্য দেখছেন';

  @override
  String notificationsNotRegistered(String reason) {
    return 'এই ফোনটি নোটিফিকেশনের জন্য নিবন্ধন করা যায়নি: $reason';
  }

  @override
  String get ringSetupTitle => 'ফোন যেন অবশ্যই বাজে';

  @override
  String get ringSetupHint =>
      'অ্যাপ বন্ধ বা স্ক্রিন বন্ধ থাকলেও অর্ডারে ফোন বাজাতে এগুলোর অনুমতি লাগবে।';

  @override
  String get ringSetupTileHint => 'অ্যাপ ও স্ক্রিন বন্ধ থাকলেও বাজবে';

  @override
  String get stepRegistered => 'এই ফোন অর্ডার সতর্কতার জন্য নিবন্ধিত';

  @override
  String get stepNotifications => 'নোটিফিকেশন চালু আছে';

  @override
  String get stepBattery => 'ব্যাটারি: দোকানের ওপর কোনো সীমাবদ্ধতা নেই';

  @override
  String get stepBatteryHint =>
      'ব্যাটারি সেভিং বন্ধ অ্যাপকে বাজতে দেয় না। \"Allow\" / \"Don\'t optimise\" বেছে নিন।';

  @override
  String get stepFullScreen => 'ফুল-স্ক্রিন সতর্কতা চালু';

  @override
  String get stepFullScreenHint =>
      'যাতে নতুন অর্ডার এলে লক করা ফোনও কলের মতো জ্বলে ওঠে। Dokan-এর জন্য \"Allow full screen notifications\" চালু করুন।';

  @override
  String get stepAutostart => 'অটোস্টার্ট চালু আছে';

  @override
  String get stepAutostartHint =>
      'Xiaomi, Realme, Oppo, Vivo, Tecno, Infinix: যে পেজ খুলবে সেখানে দোকান খুঁজে চালু করুন।';

  @override
  String get stepRecents => 'সাম্প্রতিক অ্যাপে দোকান রাখুন';

  @override
  String get stepRecentsHint =>
      'সোয়াইপ করে সরাবেন না। সাম্প্রতিক অ্যাপে লক আইকন থাকলে দোকান লক করে রাখুন।';

  @override
  String get fix => 'ঠিক করুন';

  @override
  String get open => 'খুলুন';

  @override
  String get testRing => 'বাজিয়ে দেখুন';

  @override
  String get testRingHint =>
      'আপনার বাছাই করা শব্দটি অ্যালার্ম ভলিউমে বাজবে। কম শোনালে ফোনের অ্যালার্ম ভলিউম বাড়ান।';

  @override
  String get placingOrder => 'অর্ডার পাঠানো হচ্ছে…';

  @override
  String get needAddressFirst => 'অর্ডার করতে ডেলিভারি ঠিকানা যোগ করুন';

  @override
  String get needPhoneFirst => 'অর্ডার করতে মোবাইল নম্বর লিখুন';

  @override
  String get serverWakingHint =>
      'দোকান জাগছে – এক মিনিট পর্যন্ত লাগতে পারে। অ্যাপটি খোলা রাখুন।';

  @override
  String get errorGeneric => 'কিছু একটা ভুল হয়েছে';

  @override
  String get add => 'যোগ করুন';

  @override
  String get addToCart => 'ব্যাগে যোগ করুন';

  @override
  String get addedToCart => 'যোগ হয়েছে';

  @override
  String onlyLeft(String count) {
    return 'মাত্র $countটি বাকি';
  }

  @override
  String get outOfStock => 'স্টকে নেই';

  @override
  String get viewCart => 'ব্যাগ দেখুন';

  @override
  String get viewNotification => 'দেখুন';

  @override
  String cartItemsCount(int count) {
    String _temp0 = intl.Intl.pluralLogic(
      count,
      locale: localeName,
      other: '$countটি পণ্য',
      one: '১টি পণ্য',
    );
    return '$_temp0';
  }

  @override
  String get cart => 'ব্যাগ';

  @override
  String get cartEmpty => 'আপনার ব্যাগ খালি';

  @override
  String get cartEmptyHint => 'যা যোগ করবেন তা এখানে অপেক্ষা করবে।';

  @override
  String get startShopping => 'কেনাকাটা শুরু করুন';

  @override
  String youSave(String amount) {
    return 'আপনি বাঁচালেন $amount';
  }

  @override
  String addMoreForFreeDelivery(String amount) {
    return 'আরও $amount যোগ করলে ডেলিভারি ফ্রি';
  }

  @override
  String get freeDelivery => 'ফ্রি ডেলিভারি';

  @override
  String get haveACoupon => 'কুপন আছে?';

  @override
  String get couponCode => 'কুপন কোড';

  @override
  String get apply => 'প্রয়োগ';

  @override
  String get remove => 'সরান';

  @override
  String get subtotal => 'মোট পণ্যমূল্য';

  @override
  String get discount => 'ছাড়';

  @override
  String get coupon => 'কুপন';

  @override
  String get tax => 'কর';

  @override
  String get deliveryFee => 'ডেলিভারি চার্জ';

  @override
  String get total => 'সর্বমোট';

  @override
  String get checkout => 'অর্ডার করুন';

  @override
  String get priceChangedNotice =>
      'কিছু পণ্যের দাম বদলেছে। এখানে বর্তমান দাম দেখানো হচ্ছে।';

  @override
  String get fixCartFirst => 'ব্যাগে চিহ্নিত পণ্যগুলো একবার দেখে নিন।';

  @override
  String get deliverTo => 'ডেলিভারি ঠিকানা';

  @override
  String get addAddress => 'ঠিকানা যোগ করুন';

  @override
  String get newAddress => 'নতুন ঠিকানা';

  @override
  String get editAddress => 'ঠিকানা সম্পাদনা';

  @override
  String get addressLabel => 'নাম';

  @override
  String get addressLabelHome => 'বাসা';

  @override
  String get addressLabelOffice => 'অফিস';

  @override
  String get recipientName => 'প্রাপকের নাম';

  @override
  String get phone => 'ফোন';

  @override
  String get addressLine => 'বাসা, রোড, ব্লক';

  @override
  String get area => 'এলাকা';

  @override
  String get city => 'শহর';

  @override
  String get saveAddress => 'ঠিকানা সংরক্ষণ';

  @override
  String get requiredField => 'আবশ্যক';

  @override
  String get payment => 'পেমেন্ট';

  @override
  String get cashOnDelivery => 'ক্যাশ অন ডেলিভারি';

  @override
  String get cashOnDeliveryHint => 'পণ্য পৌঁছালে রাইডারকে টাকা দিন।';

  @override
  String get payOnline => 'অনলাইনে পেমেন্ট';

  @override
  String get payOnlineHint => 'বিকাশ, কার্ড বা ব্যাংক - শীঘ্রই আসছে।';

  @override
  String get orderNotes => 'দোকানের জন্য নোট (ঐচ্ছিক)';

  @override
  String get orderNotesHint => 'দুইবার বেল বাজাবেন, গেটে রেখে যাবেন...';

  @override
  String get placeOrder => 'অর্ডার নিশ্চিত করুন';

  @override
  String placeOrderFor(String amount) {
    return 'অর্ডার নিশ্চিত করুন · $amount';
  }

  @override
  String get orderPlaced => 'অর্ডার হয়ে গেছে!';

  @override
  String orderPlacedThanks(String name) {
    return 'ধন্যবাদ, $name। আমরা আপনার অর্ডার প্রস্তুত করছি।';
  }

  @override
  String orderNumber(String number) {
    return 'অর্ডার $number';
  }

  @override
  String get trackOrder => 'অর্ডার ট্র্যাক করুন';

  @override
  String get continueShopping => 'কেনাকাটা চালিয়ে যান';

  @override
  String get myOrders => 'আমার অর্ডার';

  @override
  String get noOrdersYet => 'এখনও কোনো অর্ডার নেই';

  @override
  String get noOrdersYetHint => 'আপনার অর্ডারগুলো এখানে দেখা যাবে।';

  @override
  String get orderDetails => 'অর্ডারের বিবরণ';

  @override
  String get items => 'পণ্য';

  @override
  String get deliveryAddress => 'ডেলিভারি ঠিকানা';

  @override
  String get paidWith => 'পেমেন্ট';

  @override
  String get paymentPending => 'পেমেন্ট বাকি';

  @override
  String get paid => 'পরিশোধিত';

  @override
  String get cancelOrder => 'অর্ডার বাতিল';

  @override
  String get cancelOrderQuestion => 'এই অর্ডার বাতিল করবেন?';

  @override
  String get cancelOrderWarning =>
      'পণ্য আবার তাকে ফিরে যাবে, কোনো টাকা কাটা হবে না।';

  @override
  String get keepOrder => 'অর্ডার রাখুন';

  @override
  String get yesCancel => 'হ্যাঁ, বাতিল করুন';

  @override
  String get orderCancelled => 'অর্ডার বাতিল হয়েছে';

  @override
  String cancelledReason(String reason) {
    return 'কারণ: $reason';
  }

  @override
  String get rider => 'রাইডার';

  @override
  String get statusPending => 'অর্ডার গৃহীত';

  @override
  String get statusConfirmed => 'নিশ্চিত হয়েছে';

  @override
  String get statusProcessing => 'প্যাক হচ্ছে';

  @override
  String get statusShipped => 'রওনা হয়েছে';

  @override
  String get statusOutForDelivery => 'ডেলিভারির পথে';

  @override
  String get statusDelivered => 'পৌঁছে গেছে';

  @override
  String get statusCompleted => 'সম্পন্ন';

  @override
  String get statusCancelled => 'বাতিল';

  @override
  String get statusReturned => 'ফেরত';

  @override
  String get shopOrders => 'গ্রাহকদের অর্ডার';

  @override
  String get openOrders => 'চলমান';

  @override
  String get allOrders => 'সব';

  @override
  String get markConfirmed => 'অর্ডার নিশ্চিত করুন';

  @override
  String get markProcessing => 'প্যাকিং শুরু';

  @override
  String get markShipped => 'রাইডারকে দেওয়া হয়েছে';

  @override
  String get markOutForDelivery => 'ডেলিভারির পথে';

  @override
  String get markDelivered => 'পৌঁছে দেওয়া হয়েছে';

  @override
  String get markCompleted => 'সম্পন্ন করুন';

  @override
  String get customer => 'ক্রেতা';

  @override
  String get orderUpdated => 'অর্ডার হালনাগাদ হয়েছে';

  @override
  String quantityTimesPrice(String count, String price) {
    return '$count × $price';
  }

  @override
  String get today => 'আজ';

  @override
  String get shopToday => 'আজকের দোকান';

  @override
  String get ordersToday => 'আজকের অর্ডার';

  @override
  String get salesToday => 'আজকের বিক্রি';

  @override
  String get awaitingConfirmation => 'নিশ্চিতের অপেক্ষায়';

  @override
  String get outOnTheRoad => 'ডেলিভারির পথে';

  @override
  String get last30Days => 'গত ৩০ দিন';

  @override
  String ordersCount(int count) {
    String _temp0 = intl.Intl.pluralLogic(
      count,
      locale: localeName,
      other: '$countটি অর্ডার',
      one: '১টি অর্ডার',
    );
    return '$_temp0';
  }

  @override
  String get averageOrder => 'গড় অর্ডার';

  @override
  String get topItems => 'সবচেয়ে বেশি বিক্রি';

  @override
  String get stock => 'মজুদ';

  @override
  String get lowStock => 'কম মজুদ';

  @override
  String get allStock => 'সব';

  @override
  String inStock(String count) {
    return '$countটি মজুদে';
  }

  @override
  String reorderAt(String count) {
    return '$count-এ পুনরায় অর্ডার';
  }

  @override
  String get adjustStock => 'মজুদ সমন্বয়';

  @override
  String get addStock => 'যোগ';

  @override
  String get removeStock => 'বাদ';

  @override
  String get quantity => 'পরিমাণ';

  @override
  String get reason => 'কারণ';

  @override
  String get reasonHint => 'গণনা, ক্ষতিগ্রস্ত, মেয়াদোত্তীর্ণ...';

  @override
  String reasonNewPurchase(String date) {
    return 'নতুন ক্রয়, $date';
  }

  @override
  String get reasonShopSold => 'দোকানে বিক্রি';

  @override
  String get stockUpdated => 'মজুদ হালনাগাদ হয়েছে';

  @override
  String get noStockYet => 'এখনও কোনো মজুদ নেই';

  @override
  String get adjustItems => 'পণ্য সমন্বয়';

  @override
  String get adjustItemsHint =>
      'কিছু কম আছে? শেষ হয়ে গেছে? নোটে বাড়তি কিছু চেয়েছে? যা আসলে পৌঁছাবে তা ঠিক করুন।';

  @override
  String get customerNote => 'ক্রেতার নোট';

  @override
  String get customerNoteHint =>
      'অর্ডারের সময় ক্রেতা এটা লিখেছেন - প্যাক করার আগে দেখে নিন।';

  @override
  String get callCustomer => 'কল করুন';

  @override
  String get addItem => 'পণ্য যোগ করুন';

  @override
  String get searchToAdd => 'দোকানে খুঁজুন';

  @override
  String get addedAtTodaysPrice => 'আজকের দামে যোগ হয়েছে';

  @override
  String get whatWasAgreed => 'ক্রেতার সাথে যা কথা হয়েছে';

  @override
  String get whatWasAgreedHint => 'ফোন করেছি, চাল কম, চিনি যোগ...';

  @override
  String get saveDelivery => 'ডেলিভারি তালিকা সংরক্ষণ';

  @override
  String get deliveryAdjusted => 'ডেলিভারি তালিকা সংরক্ষিত';

  @override
  String get willBeRemoved => 'বাদ যাবে';

  @override
  String get adjustedNotice =>
      'দোকান এই অর্ডারটি সমন্বয় করেছে। নিচের ইতিহাস দেখুন।';

  @override
  String get offersForYou => 'আপনার জন্য অফার';

  @override
  String get chooseSize => 'একটি সাইজ বেছে নিন';

  @override
  String get navHome => 'হোম';

  @override
  String get navOrders => 'অর্ডার';

  @override
  String get navOffers => 'অফার';

  @override
  String get navMore => 'আরও';

  @override
  String get offers => 'অফার';

  @override
  String get noOffersNow => 'এখন কোনো অফার নেই';

  @override
  String get noOffersNowHint =>
      'একটু পরে আবার দেখুন - দোকান প্রায়ই অফার দেয়।';

  @override
  String codeCopied(String code) {
    return '$code কোড কপি হয়েছে - চেকআউটে পেস্ট করুন';
  }

  @override
  String get welcomeTitle => 'স্বাগতম';

  @override
  String get welcomeHint =>
      'যে দোকান থেকে কেনেন তার কোড দিন। এটি একবারই লাগবে।';

  @override
  String get openShop => 'দোকানে ঢুকুন';

  @override
  String get shopNotFound => 'এই কোডে কোনো দোকান নেই';

  @override
  String get createAccount => 'অ্যাকাউন্ট খুলুন';

  @override
  String get signInOrCreate => 'সাইন ইন করুন বা অ্যাকাউন্ট খুলুন';

  @override
  String get signInToOrder => 'অর্ডার দিতে সাইন ইন';

  @override
  String get signInToOrderHint =>
      'আপনার ঝুড়ি রাখা আছে। অর্ডার দিতে সাইন ইন করুন বা অ্যাকাউন্ট খুলুন।';

  @override
  String get signInToSeeOrders => 'অর্ডার দেখতে সাইন ইন করুন';

  @override
  String get signInToSeeOrdersHint =>
      'অ্যাকাউন্ট থাকলে আপনার অর্ডার ও ডেলিভারির অবস্থা এখানে দেখা যাবে।';

  @override
  String get browsingAsGuest => 'আপনি অ্যাকাউন্ট ছাড়া দেখছেন';

  @override
  String get browsingAsGuestHint =>
      'অর্ডারের সময় অ্যাকাউন্ট খুলুন - এক মিনিট লাগে।';

  @override
  String get phoneOrEmail => 'ফোন নম্বর বা ইমেইল';

  @override
  String get enterPhoneOrEmail => 'আপনার ফোন নম্বর বা ইমেইল দিন';

  @override
  String get phoneEmailOrUserName => 'ফোন, ইমেইল বা ইউজার নেম';

  @override
  String get fullName => 'আপনার নাম';

  @override
  String get enterYourName => 'আপনার নাম লিখুন';

  @override
  String get passwordHint => 'কমপক্ষে ৮ অক্ষর, একটি বর্ণ ও একটি সংখ্যা সহ';

  @override
  String get newHere => 'নতুন?';

  @override
  String get haveAccount => 'আগে থেকেই অ্যাকাউন্ট আছে?';

  @override
  String get continueWithGoogle => 'Google দিয়ে চালিয়ে যান';

  @override
  String get or => 'অথবা';

  @override
  String get confirmEmail => 'ইমেইল নিশ্চিত করুন';

  @override
  String codeSentTo(String target) {
    return '$target-এ ৬ সংখ্যার কোড পাঠানো হয়েছে';
  }

  @override
  String get enterCode => 'কোড লিখুন';

  @override
  String get verify => 'যাচাই করুন';

  @override
  String get resendCode => 'আবার পাঠান';

  @override
  String get codeSent => 'কোড পাঠানো হয়েছে';

  @override
  String get emailConfirmed => 'ইমেইল নিশ্চিত হয়েছে';

  @override
  String get later => 'পরে';

  @override
  String testCode(String code) {
    return 'টেস্ট বিল্ড - আপনার কোড $code';
  }

  @override
  String welcomeBack(String name) {
    return 'আবার স্বাগতম, $name';
  }

  @override
  String get accountCreated => 'অ্যাকাউন্ট খোলা হয়েছে';

  @override
  String get team => 'টিম';

  @override
  String get teamHint => 'দোকানে যারা কাজ করেন এবং তারা কী করতে পারেন।';

  @override
  String get addTeamMember => 'টিম সদস্য যোগ করুন';

  @override
  String get noTeamYet => 'এখনো কোনো টিম সদস্য নেই';

  @override
  String get noTeamYetHint => 'যারা অর্ডার নেন ও স্টক দেখেন তাদের যোগ করুন।';

  @override
  String get userName => 'ইউজার নেম';

  @override
  String get enterUserName => 'একটি ইউজার নেম দিন';

  @override
  String get role => 'ভূমিকা';

  @override
  String get chooseRole => 'একটি ভূমিকা বেছে নিন';

  @override
  String get homeBranch => 'নিজস্ব শাখা';

  @override
  String get everyBranch => 'সব শাখা';

  @override
  String teamMemberAdded(String name) {
    return '$name যোগ হয়েছে';
  }

  @override
  String get inactive => 'নিষ্ক্রিয়';

  @override
  String get email => 'ইমেইল';

  @override
  String get guest => 'অতিথি';

  @override
  String get personName => 'নাম';

  @override
  String get yourMobileNumber => 'আপনার মোবাইল নম্বর';

  @override
  String get mobileNumberHint =>
      'অর্ডার নিয়ে দোকান এই নম্বরে ফোন করবে। একবারই চাওয়া হবে।';

  @override
  String get enterMobileNumber => 'আপনার মোবাইল নম্বর দিন';

  @override
  String get mobileNumberSaved => 'মোবাইল নম্বর সংরক্ষিত';

  @override
  String waitingToConfirm(int count) {
    return '$countটি নিশ্চিত হওয়ার অপেক্ষায়';
  }

  @override
  String get nothingWaiting => 'কিছু অপেক্ষায় নেই';

  @override
  String get due => 'বাকি';

  @override
  String dueAmount(String amount) {
    return 'বাকি $amount';
  }

  @override
  String get moneyDue => 'বাকি টাকা';

  @override
  String get paymentDue => 'টাকা বাকি - পরে দেবেন';

  @override
  String get cashCollectedQuestion => 'টাকা নেওয়া হয়েছে?';

  @override
  String get cashCollectedHint =>
      'গ্রাহক পরে দিলে অর্ডারটি পরিশোধ চিহ্নিত না করা পর্যন্ত বাকি তালিকায় থাকবে।';

  @override
  String get collected => 'নেওয়া হয়েছে';

  @override
  String get payLater => 'পরে দেবেন';

  @override
  String get markPaid => 'পরিশোধ চিহ্নিত করুন';

  @override
  String get markedPaid => 'পরিশোধ চিহ্নিত হয়েছে';

  @override
  String get currentOffers => 'চলমান অফার';

  @override
  String get reducedPrices => 'কম দামে';

  @override
  String endsOn(String date) {
    return 'শেষ $date';
  }

  @override
  String get off => 'ছাড়';

  @override
  String get partlyPaid => 'আংশিক পরিশোধ';

  @override
  String paidOf(String paid, String total) {
    return '$total-এর মধ্যে $paid পরিশোধ';
  }

  @override
  String get recordPayment => 'টাকা জমা লিখুন';

  @override
  String get amountReceived => 'পাওয়া টাকা';

  @override
  String get allOfIt => 'পুরোটা';

  @override
  String get nothingNow => 'এখন কিছু না';

  @override
  String get paymentRecorded => 'টাকা জমা হয়েছে';

  @override
  String get handingOver => 'বুঝিয়ে দেওয়া';

  @override
  String get anythingBack => 'কিছু ফেরত এসেছে?';

  @override
  String get anythingBackHint => 'গ্রাহক যে পণ্য যতটা রাখেননি তা ঠিক করুন।';

  @override
  String get cameBack => 'ফেরত';

  @override
  String get kept => 'রেখেছেন';

  @override
  String newTotalAbout(String amount) {
    return 'নতুন মোট প্রায় $amount';
  }

  @override
  String get cashCollectedNow => 'এখন নেওয়া টাকা';

  @override
  String get confirmDelivery => 'ডেলিভারি নিশ্চিত করুন';

  @override
  String get itemsCameBack => 'পণ্য ফেরত এসেছে';

  @override
  String get returnRecorded => 'ফেরত লেখা হয়েছে';

  @override
  String get returnReasonHint => 'কারণ - চাননি, ভুল সাইজ...';

  @override
  String get everythingBack => 'সব ফেরত এসেছে - অর্ডারটি ফেরত হিসেবে গণ্য হবে।';

  @override
  String get payOnlineSoon => 'শীঘ্রই আসছে';

  @override
  String get refundNote => 'গ্রাহককে টাকা ফেরত দিতে হবে - ইতিহাস দেখুন।';

  @override
  String get shopSetup => 'দোকান সেটআপ';

  @override
  String get shopSetupHint => 'ক্যাটাগরি, পণ্য, স্টক ও দাম।';

  @override
  String get gettingStarted => 'শুরু করুন';

  @override
  String get stepCategories => 'ক্যাটাগরি যোগ করুন';

  @override
  String get stepUnits => 'একক যোগ করুন';

  @override
  String get stepItems => 'পণ্য যোগ করুন';

  @override
  String get stepStock => 'শুরুর স্টক দিন';

  @override
  String get stepDone => 'হয়ে গেছে';

  @override
  String get categories => 'ক্যাটাগরি';

  @override
  String get brandsAndUnits => 'ব্র্যান্ড ও একক';

  @override
  String get brands => 'ব্র্যান্ড';

  @override
  String get units => 'একক';

  @override
  String get uploadItems => 'পণ্য আপলোড (Excel)';

  @override
  String get uploadItemsHint => 'একটি শিটে পুরো তাক - পণ্য, ক্যাটাগরি, স্টক।';

  @override
  String get todaysPrices => 'আজকের দাম (Excel)';

  @override
  String get todaysPricesHint =>
      'ডাউনলোড করুন, যে দাম বদলেছে তা লিখুন, আপলোড করুন। প্রতিদিন সকালে।';

  @override
  String get openingStock => 'শুরুর স্টক';

  @override
  String get openingStockHint => 'আজ তাকে যা আছে, একবার গুনে।';

  @override
  String get addCategory => 'ক্যাটাগরি যোগ করুন';

  @override
  String get editCategory => 'ক্যাটাগরি সম্পাদনা';

  @override
  String get parentCategory => 'মূল ক্যাটাগরি';

  @override
  String get noParent => 'নেই (প্রথম স্তর)';

  @override
  String get imageUrl => 'ছবির লিংক';

  @override
  String get addBrand => 'ব্র্যান্ড যোগ করুন';

  @override
  String get addUnit => 'একক যোগ করুন';

  @override
  String get shortName => 'সংক্ষিপ্ত নাম';

  @override
  String get decimalPlaces => 'দশমিক';

  @override
  String get decimalsHint => 'পিস হলে ০, কেজি/লিটার হলে ৩';

  @override
  String get newItem => 'নতুন পণ্য';

  @override
  String get editItem => 'পণ্য সম্পাদনা';

  @override
  String get searchItems => 'পণ্য খুঁজুন';

  @override
  String get scanBarcode => 'বারকোড স্ক্যান';

  @override
  String get scanHint => 'ক্যামেরা বারকোডের দিকে ধরুন';

  @override
  String get typeTheNumber => 'নম্বর টাইপ করুন';

  @override
  String get barcode => 'বারকোড';

  @override
  String get itemCodeLabel => 'পণ্য কোড';

  @override
  String get itemCodeHint => 'দোকান থেকে দেওয়া, বদলানো যায় না';

  @override
  String get brand => 'ব্র্যান্ড';

  @override
  String get unit => 'একক';

  @override
  String get noBrand => 'ব্র্যান্ড নেই';

  @override
  String get purchasePrice => 'ক্রয় মূল্য';

  @override
  String get sellingPrice => 'বিক্রয় মূল্য';

  @override
  String get mrpLabel => 'MRP';

  @override
  String get taxPercent => 'কর %';

  @override
  String get sellableOnline => 'অ্যাপে বিক্রি হবে';

  @override
  String get sellableOnlineHint =>
      'বন্ধ থাকলে দোকানে থাকবে কিন্তু গ্রাহক দেখবেন না।';

  @override
  String get reorderLevel => 'কম স্টকের সীমা';

  @override
  String get activeItem => 'সক্রিয়';

  @override
  String get openingQuantity => 'শুরুর পরিমাণ';

  @override
  String get openingQuantityHint => 'এখন তাকে যা আছে; সেভ করলে স্টকে যোগ হবে।';

  @override
  String get itemSaved => 'পণ্য সংরক্ষিত';

  @override
  String get categorySaved => 'ক্যাটাগরি সংরক্ষিত';

  @override
  String get brandSaved => 'ব্র্যান্ড সংরক্ষিত';

  @override
  String get unitSaved => 'একক সংরক্ষিত';

  @override
  String get priceHistory => 'দামের ইতিহাস';

  @override
  String get noPriceChanges => 'এখনো দাম বদলায়নি';

  @override
  String get fromSheet => 'শিট';

  @override
  String get byHand => 'হাতে';

  @override
  String get notFoundAddIt => 'এই বারকোডে কোনো পণ্য নেই - যোগ করবেন?';

  @override
  String get isItOneOfThese => 'এটা কি এগুলোর একটি?';

  @override
  String scannedPackIs(String name) {
    return 'প্যাকেটে লেখা: $name';
  }

  @override
  String get noneOfTheseNewItem => 'এগুলোর কোনোটি নয় - নতুন পণ্য';

  @override
  String get withBarcode => 'বারকোড দেওয়া';

  @override
  String get noBarcodeYet => 'এখনো বারকোড নেই';

  @override
  String get draftFromReference =>
      'রেফারেন্স তালিকা থেকে পূরণ করা - সংরক্ষণের আগে দেখে নিন';

  @override
  String get downloadTemplate => 'শিট ডাউনলোড করুন';

  @override
  String get downloadPriceSheet => 'আজকের দামের শিট ডাউনলোড';

  @override
  String get chooseFile => 'পূরণ করা শিট বেছে নিন';

  @override
  String get uploading => 'আপলোড হচ্ছে…';

  @override
  String get sheetResult => 'ফলাফল';

  @override
  String get uploadItemsSteps =>
      '১. শিট ডাউনলোড করুন। ২. Excel বা Google Sheets-এ প্রতি পণ্যে এক সারি পূরণ করুন - Help ট্যাবে প্রতিটি কলামের মানে আছে। ৩. এখানে আপলোড করুন। ভুল সারিগুলো দেখানো হবে; ঠিক করে আবার আপলোড করুন।';

  @override
  String get pricesSteps =>
      '১. ডাউনলোড করুন - সব পণ্য ও আজকের দাম ভরা থাকবে। ২. শুধু যে দাম বদলেছে তা লিখুন। ৩. আপলোড করুন। না ছোঁয়া সারি বাদ যাবে; প্রতিটি বদল পণ্যের দামের ইতিহাসে থাকবে।';

  @override
  String get warehouse => 'গুদাম';

  @override
  String get addLine => 'একটি লাইন যোগ করুন';

  @override
  String get rate => 'দর';

  @override
  String get postOpeningStock => 'শুরুর স্টক পোস্ট করুন';

  @override
  String get openingStockPosted => 'শুরুর স্টক পোস্ট হয়েছে';

  @override
  String get nothingToPost => 'কমপক্ষে একটি পণ্য যোগ করুন';

  @override
  String get sheetShared => 'শিট তৈরি - সেভ বা শেয়ার করুন';

  @override
  String rowsCreated(int count) {
    return '$countটি নতুন';
  }

  @override
  String rowsUpdated(int count) {
    return '$countটি হালনাগাদ';
  }

  @override
  String rowsUnchanged(int count) {
    return '$countটি অপরিবর্তিত';
  }

  @override
  String rowsFailed(int count) {
    return '$countটি পড়া যায়নি';
  }

  @override
  String stockLinesPosted(int count) {
    return '$countটি স্টক লাইন যোগ হয়েছে';
  }

  @override
  String rowLabel(int row) {
    return 'সারি $row';
  }

  @override
  String countOf(int done, int total) {
    return '$total-এর $done';
  }

  @override
  String get save => 'সংরক্ষণ';

  @override
  String get priceLabel => 'দাম';

  @override
  String get nameEnglish => 'নাম (ইংরেজি)';

  @override
  String get nameBangla => 'নাম (বাংলা)';

  @override
  String get shortNameBangla => 'সংক্ষিপ্ত নাম (বাংলা)';

  @override
  String get suggestedName => 'প্রস্তাবিত - ঠিক না হলে বদলে নিন';

  @override
  String get editBrand => 'ব্র্যান্ড সম্পাদনা';

  @override
  String get editUnit => 'একক সম্পাদনা';

  @override
  String get wholeUnits => 'পূর্ণ সংখ্যা';

  @override
  String get common => 'সাধারণ';

  @override
  String get commonCannotChange =>
      'সব দোকানের জন্য সাধারণ - এখানে বদলানো যায় না';

  @override
  String decimalsTag(int count) {
    return '$count দশমিক';
  }

  @override
  String get shownInApp => 'অ্যাপে দেখানো হয়';

  @override
  String get shownInAppHint => 'গ্রাহকরা দেখতে ও কিনতে পারবেন।';

  @override
  String get hiddenFromApp => 'শুধু দোকানে';

  @override
  String get hiddenFromAppHint =>
      'গ্রাহকরা দেখবেন না; দোকান কাউন্টারে বিক্রি করবে।';

  @override
  String get itemActive => 'সক্রিয়';

  @override
  String get itemActiveHint => 'তাকে ও স্টক তালিকায় আছে।';

  @override
  String get itemInactive => 'নিষ্ক্রিয়';

  @override
  String get itemInactiveHint => 'আবার চালু না করা পর্যন্ত কোথাও দেখা যাবে না।';

  @override
  String get invoice => 'চালান';

  @override
  String get printInvoice => 'প্রিন্ট';

  @override
  String get shareInvoice => 'শেয়ার';

  @override
  String get invoiceHint => 'রাইডারের সাথে যায়; গ্রাহক একটি কপি পান।';

  @override
  String get invoiceReady => 'চালান প্রস্তুত';

  @override
  String get emailInvoices => 'আমার চালান ইমেইলে পাঠান';

  @override
  String emailInvoicesHint(String email) {
    return 'অর্ডার বের হলে $email-এ PDF হিসেবে যাবে';
  }

  @override
  String get emailInvoicesOn => 'চালান ইমেইলে যাবে';

  @override
  String get emailInvoicesOff => 'চালান ইমেইল বন্ধ';

  @override
  String get notifications => 'নোটিফিকেশন';

  @override
  String get notificationsStaffHint => 'অর্ডার আসার সাথে সাথে জানান';

  @override
  String get notificationsCustomerHint =>
      'অর্ডার নিশ্চিত, পথে, ডেলিভারি - সব জানুন';

  @override
  String get notificationsOn => 'নোটিফিকেশন চালু';

  @override
  String get notificationsOff => 'নোটিফিকেশন বন্ধ';

  @override
  String get notificationsBlocked =>
      'ফোন এই অ্যাপের নোটিফিকেশন আটকে রেখেছে - সেটিংসে গিয়ে অনুমতি দিন';

  @override
  String get notificationsBlockedWeb =>
      'এই সাইটের নোটিফিকেশন বন্ধ আছে। iPhone: Settings → Notifications → Dokan → Allow (অ্যাপটি Home Screen-এ যোগ করা থাকতে হবে)। কম্পিউটার: ঠিকানার পাশের লক আইকনে চেপে Notifications: Allow করুন। ইনকগনিটো/প্রাইভেট উইন্ডোতে কখনোই হয় না।';

  @override
  String get orderSound => 'নতুন অর্ডারের শব্দ';

  @override
  String get orderSoundHint => 'অর্ডার এলেই বাজবে, অ্যাপ বন্ধ থাকলেও';

  @override
  String get orderSoundOff => 'শব্দ বন্ধ';

  @override
  String get playSound => 'বাজান';

  @override
  String get useThisSound => 'এই শব্দটি রাখুন';

  @override
  String get soundAlarm => 'উচ্চ শব্দের অ্যালার্ম (ভিড়ের দোকানের জন্য)';

  @override
  String get soundChime => 'ঘণ্টার সুর';

  @override
  String get soundDoorbell => 'দরজার ঘণ্টা';

  @override
  String get soundRegister => 'ক্যাশ রেজিস্টার';

  @override
  String get soundVoiceEn => 'কণ্ঠস্বর - \"Please check new order\"';

  @override
  String get soundVoiceBn => 'কণ্ঠস্বর - \"নতুন অর্ডার এসেছে চেক করুন\"';

  @override
  String get soundOff => 'বন্ধ';

  @override
  String get filters => 'ফিল্টার';

  @override
  String get subCategories => 'সাব-ক্যাটাগরি';

  @override
  String get clearFilters => 'মুছুন';

  @override
  String get showProducts => 'পণ্য দেখুন';

  @override
  String get categoryShown => 'দোকানে দেখানো হচ্ছে';

  @override
  String get categoryHidden => 'দোকানে লুকানো';

  @override
  String subCategoryCount(int count) {
    String _temp0 = intl.Intl.pluralLogic(
      count,
      locale: localeName,
      other: '$countটি সাব-ক্যাটাগরি',
      one: '১টি সাব-ক্যাটাগরি',
    );
    return '$_temp0';
  }

  @override
  String productsFound(int count) {
    String _temp0 = intl.Intl.pluralLogic(
      count,
      locale: localeName,
      other: '$countটি পণ্য',
      one: '১টি পণ্য',
      zero: 'কোনো পণ্য নেই',
    );
    return '$_temp0';
  }

  @override
  String get searchBrands => 'ব্র্যান্ড খুঁজুন';

  @override
  String showAllCount(int count) {
    return 'সব $countটি দেখুন';
  }

  @override
  String showProductsCount(int count) {
    return 'পণ্য দেখুন ($countটি ফিল্টার)';
  }

  @override
  String get itemPicture => 'ছবি';

  @override
  String get takePhoto => 'ছবি তুলুন';

  @override
  String get choosePicture => 'ছবি বেছে নিন';

  @override
  String get removePicture => 'ছবি সরান';

  @override
  String get pictureStored => 'ছবি সংরক্ষিত হয়েছে';

  @override
  String get comingSoon => 'শীঘ্রই আসছে';

  @override
  String get callShop => 'দোকানে কল করুন';

  @override
  String appVersion(String version) {
    return 'সংস্করণ $version';
  }

  @override
  String updateReady(String version) {
    return 'দোকান $version প্রস্তুত';
  }

  @override
  String updateYouHave(String version) {
    return 'আপনার আছে $version';
  }

  @override
  String get updateRequired =>
      'এই সংস্করণটি আর দোকানের সাথে কাজ করে না। চালিয়ে যেতে আপডেট করুন।';

  @override
  String get whatsNew => 'নতুন কী';

  @override
  String get updateNow => 'এখনই আপডেট করুন';

  @override
  String get install => 'ইনস্টল করুন';

  @override
  String downloading(String percent) {
    return 'ডাউনলোড হচ্ছে… $percent%';
  }

  @override
  String get openingInstaller => 'ইনস্টলার খুলছে…';

  @override
  String get updateFailed =>
      'আপডেট ডাউনলোড করা যায়নি। সংযোগ দেখে আবার চেষ্টা করুন।';

  @override
  String get updateAvailable => 'আপডেট পাওয়া যাচ্ছে';

  @override
  String updateTo(String version) {
    return '$version সংস্করণে আপডেট করুন';
  }

  @override
  String get appUpdate => 'অ্যাপ আপডেট';

  @override
  String get checkingForUpdate => 'আপডেট খোঁজা হচ্ছে…';

  @override
  String get upToDate => 'আপনার অ্যাপটি সর্বশেষ সংস্করণের';

  @override
  String get ourShops => 'আমাদের দোকান';

  @override
  String get findShops => 'কাছের দোকান খুঁজুন';

  @override
  String get nearMe => 'আমার কাছে';

  @override
  String shopsNearestFirst(String count) {
    return '$countটি দোকান · কাছেরটা আগে';
  }

  @override
  String shopsCount(String count) {
    return '$countটি দোকান';
  }

  @override
  String get shoppingHere => 'এখান থেকে কিনছেন';

  @override
  String get shopHere => 'এখান থেকে কিনুন';

  @override
  String get directions => 'পথ দেখুন';

  @override
  String get locationNotSet => 'ঠিকানা এখনো ম্যাপে দেওয়া হয়নি';

  @override
  String kmAway(String distance) {
    return '$distance কিমি দূরে';
  }

  @override
  String metersAway(String distance) {
    return '$distance মিটার দূরে';
  }

  @override
  String get locationBlocked => 'লোকেশন বন্ধ - সব দোকান দেখানো হচ্ছে';

  @override
  String get findingYou => 'আপনাকে খোঁজা হচ্ছে…';

  @override
  String get setLocationOnMap => 'ম্যাপে দোকানের জায়গা দিন';

  @override
  String get onTheMap => 'ম্যাপে আছে';

  @override
  String get moveMapHint => 'ম্যাপ সরিয়ে পিনটি দোকানের ওপর রাখুন';

  @override
  String get imAtTheShop => 'আমি দোকানে আছি';

  @override
  String get saveLocation => 'জায়গা সেভ করুন';

  @override
  String get locationSaved => 'দোকানের জায়গা সেভ হয়েছে';

  @override
  String get scanInBox => 'বারকোডটি বক্সের ভেতরে রাখুন';

  @override
  String get scanHolding => 'স্থির রাখুন…';

  @override
  String get checkTheNumber =>
      'নম্বরের শেষ অঙ্কটি মিলছে না - নম্বরটি আবার দেখুন। যেমন লিখেছেন তেমনই রাখতে আবার চাপুন।';

  @override
  String get typeToSearch => 'খুঁজতে লিখুন';

  @override
  String get nothingMatches => 'কিছু মেলেনি';

  @override
  String get askTheShop => 'পণ্য খুঁজে পাননি? দোকানকে বলুন';

  @override
  String get askTheShopHint => 'তারা এনে দেওয়ার চেষ্টা করবে।';

  @override
  String get askItemName => 'কী দরকার?';

  @override
  String get askAnother => 'আরও একটি চাই';

  @override
  String get youAskedFor => 'আপনি চেয়েছিলেন';

  @override
  String get customerAskedFor => 'ক্রেতা চেয়েছেন';

  @override
  String get requestWaiting => 'দোকানের উত্তরের অপেক্ষায়';

  @override
  String get requestAdded => 'যোগ হয়েছে';

  @override
  String get notAvailable => 'পাওয়া যায়নি';

  @override
  String get addToOrder => 'অর্ডারে যোগ করুন';

  @override
  String get pickTheItem => 'পণ্য বাছুন';

  @override
  String get priceEach => 'প্রতিটির দাম';

  @override
  String get changeItems => 'পণ্য বদলান';

  @override
  String get changeItemsHint =>
      'যা ভুলে গেছেন যোগ করুন বা পরিমাণ বদলান। দোকান অর্ডার গ্রহণ করার আগ পর্যন্ত এটা করা যাবে।';

  @override
  String get saveChanges => 'পরিবর্তন সংরক্ষণ করুন';

  @override
  String get reopenOrder => 'অর্ডার আবার চালু করুন';

  @override
  String get orderReopened => 'অর্ডার আবার চালু হয়েছে';

  @override
  String get orderAgain => 'আবার অর্ডার করুন';

  @override
  String get orderAgainAdded => 'কার্টে যোগ হয়েছে';

  @override
  String orderAgainSkipped(String count) {
    return '$countটি পণ্য এখন পাওয়া যাচ্ছে না';
  }

  @override
  String get newSale => 'নতুন বিক্রি';

  @override
  String get scanOrSearch => 'স্ক্যান করুন বা পণ্য খুঁজুন';

  @override
  String get saleEmpty => 'প্রথম পণ্য যোগ করতে বারকোড স্ক্যান করুন বা খুঁজুন';

  @override
  String get walkInCustomer => 'সাধারণ ক্রেতা';

  @override
  String get changeCustomer => 'বদলান';

  @override
  String get findCustomer => 'মোবাইল নম্বর বা নাম';

  @override
  String get orTypeNameAndMobile => 'অথবা ইনভয়েসের জন্য নাম ও মোবাইল লিখুন';

  @override
  String get customerNameLabel => 'নাম';

  @override
  String get mobileNumber => 'মোবাইল নম্বর';

  @override
  String get useTheseDetails => 'এই তথ্য ব্যবহার করুন';

  @override
  String get noNameNeeded => 'সাধারণ ক্রেতা, নাম ছাড়া';

  @override
  String completeSale(String amount) {
    return 'বিক্রি সম্পন্ন · $amount';
  }

  @override
  String saleDone(String number) {
    return 'বিক্রি $number সম্পন্ন';
  }

  @override
  String get saleDoneHint => 'নগদে পরিশোধিত। ইনভয়েস প্রিন্ট বা শেয়ার করুন।';

  @override
  String get nextSale => 'পরের বিক্রি';

  @override
  String get noItemWithBarcode => 'এই বারকোডে কোনো পণ্য নেই';

  @override
  String get counterSale => 'কাউন্টার বিক্রি';

  @override
  String get paidInCash => 'নগদে পরিশোধিত';

  @override
  String get clearSaleQuestion => 'এই বিক্রি মুছে ফেলবেন?';

  @override
  String get clearSale => 'মুছুন';

  @override
  String get orderChangedByCustomer => 'ক্রেতা অর্ডারটি পরিবর্তন করেছেন';

  @override
  String get checkingSources => 'সব উৎসের সাথে মিলিয়ে দেখা হচ্ছে…';

  @override
  String get checkFixFirst => 'সংরক্ষণের আগে ঠিক করুন';

  @override
  String get checkPleaseLook => 'একবার দেখে নিন';

  @override
  String get checkLooksRight => 'ঠিক আছে মনে হচ্ছে';

  @override
  String checkVerified(int count) {
    final intl.NumberFormat countNumberFormat =
        intl.NumberFormat.decimalPattern(localeName);
    final String countString = countNumberFormat.format(count);

    return '$countStringটি উৎসের সাথে মিলেছে';
  }

  @override
  String get checkUnknownTitle => 'এই বারকোড এখনো কেউ চেনে না';

  @override
  String checkOrigin(String country) {
    return 'বারকোড নিবন্ধিত: $country';
  }

  @override
  String get checkRecheck => 'আবার মিলিয়ে দেখুন';

  @override
  String get useThis => 'নিন';

  @override
  String get checkBarcodeInvalid =>
      'বারকোডের শেষ অঙ্ক মিলছে না - আবার স্ক্যান করুন বা নম্বরটি দেখুন।';

  @override
  String get checkBarcodeStoreOnly =>
      'দোকানের নিজের ছাপা কোড - অন্য কোনো উৎস এটি চেনে না।';

  @override
  String checkBarcodeDuplicate(String item) {
    return 'এই বারকোড আগেই $item-এ আছে।';
  }

  @override
  String get checkUnknown =>
      'কোনো তালিকা বা পণ্য-ডেটাবেস এই বারকোড চেনে না - তথ্যগুলো নিজে দেখে নিন।';

  @override
  String checkSourcesDisagree(String names) {
    return 'উৎসগুলো একমত নয় - এটিকে \"$names\" নামেও বলা হয়েছে।';
  }

  @override
  String checkReferenceDoubtful(String name) {
    return 'রেফারেন্স তালিকায় এর নাম \"$name\", কিন্তু অন্য উৎসগুলো একমত নয়।';
  }

  @override
  String checkSizeConflict(String sizes) {
    return 'উৎসগুলো ভিন্ন ভিন্ন সাইজ দিয়েছে: $sizes।';
  }

  @override
  String checkNameMismatch(String name) {
    return 'এই বারকোডটি \"$name\"-এর।';
  }

  @override
  String checkSizeMismatch(String current, String name) {
    return 'সাইজ ভুল মনে হচ্ছে ($current)। প্যাকটি হলো \"$name\"।';
  }

  @override
  String checkSizeMissing(String name) {
    return 'প্যাকের সাইজ যোগ করুন: \"$name\"।';
  }

  @override
  String checkBrandMissing(String brand) {
    return 'ব্র্যান্ড: $brand।';
  }

  @override
  String checkBrandHint(String brand) {
    return 'প্রস্তুতকারক $brand - ব্যবহার করতে এটি ব্র্যান্ড হিসেবে যোগ করুন।';
  }

  @override
  String checkBrandMismatch(String brand, String current) {
    return 'ব্র্যান্ড $current নয়, $brand মনে হচ্ছে।';
  }

  @override
  String get checkPictureMissing => 'এই প্যাকের একটি ছবি পাওয়া গেছে।';

  @override
  String checkWhatSourcesSay(int count) {
    final intl.NumberFormat countNumberFormat =
        intl.NumberFormat.decimalPattern(localeName);
    final String countString = countNumberFormat.format(count);

    return 'কোন উৎস কী বলছে ($countString)';
  }

  @override
  String get sourceReference => 'রেফারেন্স তালিকা';

  @override
  String get sourceShops => 'দোকান অ্যাপের অন্য দোকান';

  @override
  String draftFromSource(String source) {
    return '$source থেকে পূরণ করা - সংরক্ষণের আগে দেখে নিন';
  }

  @override
  String get updateCheckFailed => 'দেখা গেল না - ইন্টারনেট আছে?';

  @override
  String get showMore => 'আরও';

  @override
  String get showLess => 'কম';

  @override
  String get cashReceived => 'নগদ পেলাম';

  @override
  String get changeToReturn => 'ফেরত দিন';

  @override
  String get shortBy => 'এখনও বাকি';

  @override
  String get priceForThisSale => 'এই বিক্রির দাম';

  @override
  String get saleNote => 'ইনভয়েসে নোট (ঐচ্ছিক)';

  @override
  String requestsWaiting(int count) {
    return '$countটি অপেক্ষায়';
  }

  @override
  String get requestsClosed => 'এই অর্ডার আর বদলানো যাবে না।';

  @override
  String get requestNeedsAnswer => 'যোগ করুন, অথবা পাওয়া যায়নি বলুন';
}
