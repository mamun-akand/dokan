import 'dart:async';

import 'package:flutter/foundation.dart';
import 'package:flutter/widgets.dart';
import 'package:flutter_localizations/flutter_localizations.dart';
import 'package:intl/intl.dart' as intl;

import 'app_localizations_bn.dart';
import 'app_localizations_en.dart';

// ignore_for_file: type=lint

/// Callers can lookup localized strings with an instance of AppLocalizations
/// returned by `AppLocalizations.of(context)`.
///
/// Applications need to include `AppLocalizations.delegate()` in their app's
/// `localizationDelegates` list, and the locales they support in the app's
/// `supportedLocales` list. For example:
///
/// ```dart
/// import 'l10n/app_localizations.dart';
///
/// return MaterialApp(
///   localizationsDelegates: AppLocalizations.localizationsDelegates,
///   supportedLocales: AppLocalizations.supportedLocales,
///   home: MyApplicationHome(),
/// );
/// ```
///
/// ## Update pubspec.yaml
///
/// Please make sure to update your pubspec.yaml to include the following
/// packages:
///
/// ```yaml
/// dependencies:
///   # Internationalization support.
///   flutter_localizations:
///     sdk: flutter
///   intl: any # Use the pinned version from flutter_localizations
///
///   # Rest of dependencies
/// ```
///
/// ## iOS Applications
///
/// iOS applications define key application metadata, including supported
/// locales, in an Info.plist file that is built into the application bundle.
/// To configure the locales supported by your app, you’ll need to edit this
/// file.
///
/// First, open your project’s ios/Runner.xcworkspace Xcode workspace file.
/// Then, in the Project Navigator, open the Info.plist file under the Runner
/// project’s Runner folder.
///
/// Next, select the Information Property List item, select Add Item from the
/// Editor menu, then select Localizations from the pop-up menu.
///
/// Select and expand the newly-created Localizations item then, for each
/// locale your application supports, add a new item and select the locale
/// you wish to add from the pop-up menu in the Value field. This list should
/// be consistent with the languages listed in the AppLocalizations.supportedLocales
/// property.
abstract class AppLocalizations {
  AppLocalizations(String locale)
    : localeName = intl.Intl.canonicalizedLocale(locale.toString());

  final String localeName;

  static AppLocalizations of(BuildContext context) {
    return Localizations.of<AppLocalizations>(context, AppLocalizations)!;
  }

  static const LocalizationsDelegate<AppLocalizations> delegate =
      _AppLocalizationsDelegate();

  /// A list of this localizations delegate along with the default localizations
  /// delegates.
  ///
  /// Returns a list of localizations delegates containing this delegate along with
  /// GlobalMaterialLocalizations.delegate, GlobalCupertinoLocalizations.delegate,
  /// and GlobalWidgetsLocalizations.delegate.
  ///
  /// Additional delegates can be added by appending to this list in
  /// MaterialApp. This list does not have to be used at all if a custom list
  /// of delegates is preferred or required.
  static const List<LocalizationsDelegate<dynamic>> localizationsDelegates =
      <LocalizationsDelegate<dynamic>>[
        delegate,
        GlobalMaterialLocalizations.delegate,
        GlobalCupertinoLocalizations.delegate,
        GlobalWidgetsLocalizations.delegate,
      ];

  /// A list of this localizations delegate's supported locales.
  static const List<Locale> supportedLocales = <Locale>[
    Locale('bn'),
    Locale('en'),
  ];

  /// No description provided for @appTitle.
  ///
  /// In en, this message translates to:
  /// **'Dokan'**
  String get appTitle;

  /// No description provided for @languageName.
  ///
  /// In en, this message translates to:
  /// **'English'**
  String get languageName;

  /// No description provided for @switchToOtherLanguage.
  ///
  /// In en, this message translates to:
  /// **'বাংলা'**
  String get switchToOtherLanguage;

  /// No description provided for @signIn.
  ///
  /// In en, this message translates to:
  /// **'Sign in'**
  String get signIn;

  /// No description provided for @signInHint.
  ///
  /// In en, this message translates to:
  /// **'Use the shop code your administrator gave you.'**
  String get signInHint;

  /// No description provided for @shopCode.
  ///
  /// In en, this message translates to:
  /// **'Shop code'**
  String get shopCode;

  /// No description provided for @emailOrUserName.
  ///
  /// In en, this message translates to:
  /// **'Email or user name'**
  String get emailOrUserName;

  /// No description provided for @password.
  ///
  /// In en, this message translates to:
  /// **'Password'**
  String get password;

  /// No description provided for @enterShopCode.
  ///
  /// In en, this message translates to:
  /// **'Enter your shop code'**
  String get enterShopCode;

  /// No description provided for @enterEmailOrUserName.
  ///
  /// In en, this message translates to:
  /// **'Enter your email or user name'**
  String get enterEmailOrUserName;

  /// No description provided for @enterPassword.
  ///
  /// In en, this message translates to:
  /// **'Enter your password'**
  String get enterPassword;

  /// No description provided for @useDemoAccount.
  ///
  /// In en, this message translates to:
  /// **'Use demo account'**
  String get useDemoAccount;

  /// No description provided for @change.
  ///
  /// In en, this message translates to:
  /// **'Change'**
  String get change;

  /// No description provided for @tabHome.
  ///
  /// In en, this message translates to:
  /// **'Home'**
  String get tabHome;

  /// No description provided for @tabShop.
  ///
  /// In en, this message translates to:
  /// **'Shop'**
  String get tabShop;

  /// No description provided for @tabProfile.
  ///
  /// In en, this message translates to:
  /// **'Profile'**
  String get tabProfile;

  /// No description provided for @goodMorning.
  ///
  /// In en, this message translates to:
  /// **'Good morning'**
  String get goodMorning;

  /// No description provided for @goodAfternoon.
  ///
  /// In en, this message translates to:
  /// **'Good afternoon'**
  String get goodAfternoon;

  /// No description provided for @goodEvening.
  ///
  /// In en, this message translates to:
  /// **'Good evening'**
  String get goodEvening;

  /// No description provided for @switchBranch.
  ///
  /// In en, this message translates to:
  /// **'Switch branch'**
  String get switchBranch;

  /// No description provided for @switchAction.
  ///
  /// In en, this message translates to:
  /// **'Switch'**
  String get switchAction;

  /// No description provided for @noBranchSelected.
  ///
  /// In en, this message translates to:
  /// **'No branch selected'**
  String get noBranchSelected;

  /// No description provided for @nowWorkingIn.
  ///
  /// In en, this message translates to:
  /// **'Now working in {branch}'**
  String nowWorkingIn(String branch);

  /// No description provided for @defaultLabel.
  ///
  /// In en, this message translates to:
  /// **'Default'**
  String get defaultLabel;

  /// No description provided for @branches.
  ///
  /// In en, this message translates to:
  /// **'Branches'**
  String get branches;

  /// No description provided for @warehouses.
  ///
  /// In en, this message translates to:
  /// **'Warehouses'**
  String get warehouses;

  /// No description provided for @yourAccess.
  ///
  /// In en, this message translates to:
  /// **'Your access'**
  String get yourAccess;

  /// No description provided for @allBranches.
  ///
  /// In en, this message translates to:
  /// **'All branches'**
  String get allBranches;

  /// No description provided for @permissionsCount.
  ///
  /// In en, this message translates to:
  /// **'{count} permissions'**
  String permissionsCount(int count);

  /// No description provided for @itemsCount.
  ///
  /// In en, this message translates to:
  /// **'{count} items'**
  String itemsCount(int count);

  /// No description provided for @searchProducts.
  ///
  /// In en, this message translates to:
  /// **'Search products'**
  String get searchProducts;

  /// No description provided for @all.
  ///
  /// In en, this message translates to:
  /// **'All'**
  String get all;

  /// No description provided for @nothingHereYet.
  ///
  /// In en, this message translates to:
  /// **'Nothing here yet.'**
  String get nothingHereYet;

  /// No description provided for @inStoreOnly.
  ///
  /// In en, this message translates to:
  /// **'In store only'**
  String get inStoreOnly;

  /// No description provided for @options.
  ///
  /// In en, this message translates to:
  /// **'Options'**
  String get options;

  /// No description provided for @about.
  ///
  /// In en, this message translates to:
  /// **'About'**
  String get about;

  /// No description provided for @itemCode.
  ///
  /// In en, this message translates to:
  /// **'Item code'**
  String get itemCode;

  /// No description provided for @category.
  ///
  /// In en, this message translates to:
  /// **'Category'**
  String get category;

  /// No description provided for @priceSource.
  ///
  /// In en, this message translates to:
  /// **'Price source'**
  String get priceSource;

  /// No description provided for @priceSourceBranch.
  ///
  /// In en, this message translates to:
  /// **'This branch'**
  String get priceSourceBranch;

  /// No description provided for @priceSourceVariant.
  ///
  /// In en, this message translates to:
  /// **'Option price'**
  String get priceSourceVariant;

  /// No description provided for @priceSourceCatalog.
  ///
  /// In en, this message translates to:
  /// **'Catalog'**
  String get priceSourceCatalog;

  /// No description provided for @savePercent.
  ///
  /// In en, this message translates to:
  /// **'Save {percent}%'**
  String savePercent(String percent);

  /// No description provided for @perUnit.
  ///
  /// In en, this message translates to:
  /// **'per {unit}'**
  String perUnit(String unit);

  /// No description provided for @noBranchesYet.
  ///
  /// In en, this message translates to:
  /// **'No branches yet.'**
  String get noBranchesYet;

  /// No description provided for @noWarehousesInBranch.
  ///
  /// In en, this message translates to:
  /// **'No warehouses in this branch.'**
  String get noWarehousesInBranch;

  /// No description provided for @profile.
  ///
  /// In en, this message translates to:
  /// **'Profile'**
  String get profile;

  /// No description provided for @shop.
  ///
  /// In en, this message translates to:
  /// **'Shop'**
  String get shop;

  /// No description provided for @activeBranch.
  ///
  /// In en, this message translates to:
  /// **'Active branch'**
  String get activeBranch;

  /// No description provided for @none.
  ///
  /// In en, this message translates to:
  /// **'None'**
  String get none;

  /// No description provided for @branchesAndWarehouses.
  ///
  /// In en, this message translates to:
  /// **'Branches and warehouses'**
  String get branchesAndWarehouses;

  /// No description provided for @branchesCount.
  ///
  /// In en, this message translates to:
  /// **'{count, plural, =1{1 branch} other{{count} branches}}'**
  String branchesCount(int count);

  /// No description provided for @roles.
  ///
  /// In en, this message translates to:
  /// **'Roles'**
  String get roles;

  /// No description provided for @language.
  ///
  /// In en, this message translates to:
  /// **'Language'**
  String get language;

  /// No description provided for @signOut.
  ///
  /// In en, this message translates to:
  /// **'Sign out'**
  String get signOut;

  /// No description provided for @signOutQuestion.
  ///
  /// In en, this message translates to:
  /// **'Sign out?'**
  String get signOutQuestion;

  /// No description provided for @signOutWarning.
  ///
  /// In en, this message translates to:
  /// **'You will need your password to sign back in.'**
  String get signOutWarning;

  /// No description provided for @cancel.
  ///
  /// In en, this message translates to:
  /// **'Cancel'**
  String get cancel;

  /// No description provided for @close.
  ///
  /// In en, this message translates to:
  /// **'Close'**
  String get close;

  /// No description provided for @userTypeStaff.
  ///
  /// In en, this message translates to:
  /// **'Staff'**
  String get userTypeStaff;

  /// No description provided for @userTypeCustomer.
  ///
  /// In en, this message translates to:
  /// **'Customer'**
  String get userTypeCustomer;

  /// No description provided for @roleAccountOwner.
  ///
  /// In en, this message translates to:
  /// **'Account Owner'**
  String get roleAccountOwner;

  /// No description provided for @roleAdmin.
  ///
  /// In en, this message translates to:
  /// **'Administrator'**
  String get roleAdmin;

  /// No description provided for @roleBranchManager.
  ///
  /// In en, this message translates to:
  /// **'Branch Manager'**
  String get roleBranchManager;

  /// No description provided for @roleStaff.
  ///
  /// In en, this message translates to:
  /// **'Staff'**
  String get roleStaff;

  /// No description provided for @roleCustomer.
  ///
  /// In en, this message translates to:
  /// **'Customer'**
  String get roleCustomer;

  /// No description provided for @errorCannotReachServer.
  ///
  /// In en, this message translates to:
  /// **'No internet connection. Check your connection and try again.'**
  String get errorCannotReachServer;

  /// No description provided for @errorServerTooSlow.
  ///
  /// In en, this message translates to:
  /// **'The shop is taking longer than usual to open. Try again in a moment.'**
  String get errorServerTooSlow;

  /// No description provided for @openingShop.
  ///
  /// In en, this message translates to:
  /// **'Opening the shop…'**
  String get openingShop;

  /// No description provided for @retry.
  ///
  /// In en, this message translates to:
  /// **'Try again'**
  String get retry;

  /// No description provided for @showingSavedCopy.
  ///
  /// In en, this message translates to:
  /// **'Offline – showing what was saved on this phone'**
  String get showingSavedCopy;

  /// No description provided for @notificationsNotRegistered.
  ///
  /// In en, this message translates to:
  /// **'Could not register this phone for notifications: {reason}'**
  String notificationsNotRegistered(String reason);

  /// No description provided for @ringSetupTitle.
  ///
  /// In en, this message translates to:
  /// **'Make sure the phone rings'**
  String get ringSetupTitle;

  /// No description provided for @ringSetupHint.
  ///
  /// In en, this message translates to:
  /// **'For an order to ring when the app is closed or the screen is off, the phone must allow these.'**
  String get ringSetupHint;

  /// No description provided for @ringSetupTileHint.
  ///
  /// In en, this message translates to:
  /// **'Ring with the app closed and the screen off'**
  String get ringSetupTileHint;

  /// No description provided for @stepRegistered.
  ///
  /// In en, this message translates to:
  /// **'This phone is registered for order alerts'**
  String get stepRegistered;

  /// No description provided for @stepNotifications.
  ///
  /// In en, this message translates to:
  /// **'Notifications allowed'**
  String get stepNotifications;

  /// No description provided for @stepBattery.
  ///
  /// In en, this message translates to:
  /// **'Battery: no restrictions on Dokan'**
  String get stepBattery;

  /// No description provided for @stepBatteryHint.
  ///
  /// In en, this message translates to:
  /// **'Battery saving stops closed apps from ringing. Choose \"Allow\" / \"Don\'t optimise\".'**
  String get stepBatteryHint;

  /// No description provided for @stepFullScreen.
  ///
  /// In en, this message translates to:
  /// **'Full-screen alerts allowed'**
  String get stepFullScreen;

  /// No description provided for @stepFullScreenHint.
  ///
  /// In en, this message translates to:
  /// **'So a new order lights up a locked phone like a call. Switch on \"Allow full screen notifications\" for Dokan.'**
  String get stepFullScreenHint;

  /// No description provided for @stepAutostart.
  ///
  /// In en, this message translates to:
  /// **'Autostart allowed'**
  String get stepAutostart;

  /// No description provided for @stepAutostartHint.
  ///
  /// In en, this message translates to:
  /// **'Xiaomi, Realme, Oppo, Vivo, Tecno, Infinix: find Dokan on the page that opens and switch it on.'**
  String get stepAutostartHint;

  /// No description provided for @stepRecents.
  ///
  /// In en, this message translates to:
  /// **'Keep Dokan in recent apps'**
  String get stepRecents;

  /// No description provided for @stepRecentsHint.
  ///
  /// In en, this message translates to:
  /// **'Don\'t swipe it away. If your phone has a lock icon on recent apps, lock Dokan.'**
  String get stepRecentsHint;

  /// No description provided for @fix.
  ///
  /// In en, this message translates to:
  /// **'Fix'**
  String get fix;

  /// No description provided for @open.
  ///
  /// In en, this message translates to:
  /// **'Open'**
  String get open;

  /// No description provided for @testRing.
  ///
  /// In en, this message translates to:
  /// **'Test the ring'**
  String get testRing;

  /// No description provided for @testRingHint.
  ///
  /// In en, this message translates to:
  /// **'Plays your chosen sound at alarm volume. Turn the phone\'s alarm volume up if it is quiet.'**
  String get testRingHint;

  /// No description provided for @placingOrder.
  ///
  /// In en, this message translates to:
  /// **'Placing your order…'**
  String get placingOrder;

  /// No description provided for @needAddressFirst.
  ///
  /// In en, this message translates to:
  /// **'Add a delivery address to place the order'**
  String get needAddressFirst;

  /// No description provided for @needPhoneFirst.
  ///
  /// In en, this message translates to:
  /// **'Enter your mobile number to place the order'**
  String get needPhoneFirst;

  /// No description provided for @serverWakingHint.
  ///
  /// In en, this message translates to:
  /// **'The shop is waking up – this can take up to a minute. Please keep the app open.'**
  String get serverWakingHint;

  /// No description provided for @errorGeneric.
  ///
  /// In en, this message translates to:
  /// **'Something went wrong'**
  String get errorGeneric;

  /// No description provided for @add.
  ///
  /// In en, this message translates to:
  /// **'Add'**
  String get add;

  /// No description provided for @addToCart.
  ///
  /// In en, this message translates to:
  /// **'Add to cart'**
  String get addToCart;

  /// No description provided for @addedToCart.
  ///
  /// In en, this message translates to:
  /// **'Added'**
  String get addedToCart;

  /// No description provided for @onlyLeft.
  ///
  /// In en, this message translates to:
  /// **'Only {count} left'**
  String onlyLeft(String count);

  /// No description provided for @outOfStock.
  ///
  /// In en, this message translates to:
  /// **'Out of stock'**
  String get outOfStock;

  /// No description provided for @viewCart.
  ///
  /// In en, this message translates to:
  /// **'View cart'**
  String get viewCart;

  /// No description provided for @viewNotification.
  ///
  /// In en, this message translates to:
  /// **'View'**
  String get viewNotification;

  /// No description provided for @cartItemsCount.
  ///
  /// In en, this message translates to:
  /// **'{count, plural, =1{1 item} other{{count} items}}'**
  String cartItemsCount(int count);

  /// No description provided for @cart.
  ///
  /// In en, this message translates to:
  /// **'Cart'**
  String get cart;

  /// No description provided for @cartEmpty.
  ///
  /// In en, this message translates to:
  /// **'Your basket is empty'**
  String get cartEmpty;

  /// No description provided for @cartEmptyHint.
  ///
  /// In en, this message translates to:
  /// **'Everything you add will wait for you here.'**
  String get cartEmptyHint;

  /// No description provided for @startShopping.
  ///
  /// In en, this message translates to:
  /// **'Start shopping'**
  String get startShopping;

  /// No description provided for @youSave.
  ///
  /// In en, this message translates to:
  /// **'You save {amount}'**
  String youSave(String amount);

  /// No description provided for @addMoreForFreeDelivery.
  ///
  /// In en, this message translates to:
  /// **'Add {amount} more for free delivery'**
  String addMoreForFreeDelivery(String amount);

  /// No description provided for @freeDelivery.
  ///
  /// In en, this message translates to:
  /// **'Free delivery'**
  String get freeDelivery;

  /// No description provided for @haveACoupon.
  ///
  /// In en, this message translates to:
  /// **'Have a coupon?'**
  String get haveACoupon;

  /// No description provided for @couponCode.
  ///
  /// In en, this message translates to:
  /// **'Coupon code'**
  String get couponCode;

  /// No description provided for @apply.
  ///
  /// In en, this message translates to:
  /// **'Apply'**
  String get apply;

  /// No description provided for @remove.
  ///
  /// In en, this message translates to:
  /// **'Remove'**
  String get remove;

  /// No description provided for @subtotal.
  ///
  /// In en, this message translates to:
  /// **'Subtotal'**
  String get subtotal;

  /// No description provided for @discount.
  ///
  /// In en, this message translates to:
  /// **'Discount'**
  String get discount;

  /// No description provided for @coupon.
  ///
  /// In en, this message translates to:
  /// **'Coupon'**
  String get coupon;

  /// No description provided for @tax.
  ///
  /// In en, this message translates to:
  /// **'Tax'**
  String get tax;

  /// No description provided for @deliveryFee.
  ///
  /// In en, this message translates to:
  /// **'Delivery charge'**
  String get deliveryFee;

  /// No description provided for @total.
  ///
  /// In en, this message translates to:
  /// **'Total'**
  String get total;

  /// No description provided for @checkout.
  ///
  /// In en, this message translates to:
  /// **'Checkout'**
  String get checkout;

  /// No description provided for @priceChangedNotice.
  ///
  /// In en, this message translates to:
  /// **'Some prices changed since you added them. The totals shown are current.'**
  String get priceChangedNotice;

  /// No description provided for @fixCartFirst.
  ///
  /// In en, this message translates to:
  /// **'Please review the items marked in your cart.'**
  String get fixCartFirst;

  /// No description provided for @deliverTo.
  ///
  /// In en, this message translates to:
  /// **'Deliver to'**
  String get deliverTo;

  /// No description provided for @addAddress.
  ///
  /// In en, this message translates to:
  /// **'Add address'**
  String get addAddress;

  /// No description provided for @newAddress.
  ///
  /// In en, this message translates to:
  /// **'New address'**
  String get newAddress;

  /// No description provided for @editAddress.
  ///
  /// In en, this message translates to:
  /// **'Edit address'**
  String get editAddress;

  /// No description provided for @addressLabel.
  ///
  /// In en, this message translates to:
  /// **'Label'**
  String get addressLabel;

  /// No description provided for @addressLabelHome.
  ///
  /// In en, this message translates to:
  /// **'Home'**
  String get addressLabelHome;

  /// No description provided for @addressLabelOffice.
  ///
  /// In en, this message translates to:
  /// **'Office'**
  String get addressLabelOffice;

  /// No description provided for @recipientName.
  ///
  /// In en, this message translates to:
  /// **'Recipient name'**
  String get recipientName;

  /// No description provided for @phone.
  ///
  /// In en, this message translates to:
  /// **'Phone'**
  String get phone;

  /// No description provided for @addressLine.
  ///
  /// In en, this message translates to:
  /// **'House, road, block'**
  String get addressLine;

  /// No description provided for @area.
  ///
  /// In en, this message translates to:
  /// **'Area'**
  String get area;

  /// No description provided for @city.
  ///
  /// In en, this message translates to:
  /// **'City'**
  String get city;

  /// No description provided for @saveAddress.
  ///
  /// In en, this message translates to:
  /// **'Save address'**
  String get saveAddress;

  /// No description provided for @requiredField.
  ///
  /// In en, this message translates to:
  /// **'Required'**
  String get requiredField;

  /// No description provided for @payment.
  ///
  /// In en, this message translates to:
  /// **'Payment'**
  String get payment;

  /// No description provided for @cashOnDelivery.
  ///
  /// In en, this message translates to:
  /// **'Cash on delivery'**
  String get cashOnDelivery;

  /// No description provided for @cashOnDeliveryHint.
  ///
  /// In en, this message translates to:
  /// **'Pay the rider when your order arrives.'**
  String get cashOnDeliveryHint;

  /// No description provided for @payOnline.
  ///
  /// In en, this message translates to:
  /// **'Pay online'**
  String get payOnline;

  /// No description provided for @payOnlineHint.
  ///
  /// In en, this message translates to:
  /// **'bKash, card or bank - coming soon.'**
  String get payOnlineHint;

  /// No description provided for @orderNotes.
  ///
  /// In en, this message translates to:
  /// **'Notes for the shop (optional)'**
  String get orderNotes;

  /// No description provided for @orderNotesHint.
  ///
  /// In en, this message translates to:
  /// **'Ring the bell twice, leave at the gate...'**
  String get orderNotesHint;

  /// No description provided for @placeOrder.
  ///
  /// In en, this message translates to:
  /// **'Place order'**
  String get placeOrder;

  /// No description provided for @placeOrderFor.
  ///
  /// In en, this message translates to:
  /// **'Place order · {amount}'**
  String placeOrderFor(String amount);

  /// No description provided for @orderPlaced.
  ///
  /// In en, this message translates to:
  /// **'Order placed!'**
  String get orderPlaced;

  /// No description provided for @orderPlacedThanks.
  ///
  /// In en, this message translates to:
  /// **'Thank you, {name}. We are getting your order ready.'**
  String orderPlacedThanks(String name);

  /// No description provided for @orderNumber.
  ///
  /// In en, this message translates to:
  /// **'Order {number}'**
  String orderNumber(String number);

  /// No description provided for @trackOrder.
  ///
  /// In en, this message translates to:
  /// **'Track order'**
  String get trackOrder;

  /// No description provided for @continueShopping.
  ///
  /// In en, this message translates to:
  /// **'Continue shopping'**
  String get continueShopping;

  /// No description provided for @myOrders.
  ///
  /// In en, this message translates to:
  /// **'My orders'**
  String get myOrders;

  /// No description provided for @noOrdersYet.
  ///
  /// In en, this message translates to:
  /// **'No orders yet'**
  String get noOrdersYet;

  /// No description provided for @noOrdersYetHint.
  ///
  /// In en, this message translates to:
  /// **'Your orders will show up here.'**
  String get noOrdersYetHint;

  /// No description provided for @orderDetails.
  ///
  /// In en, this message translates to:
  /// **'Order details'**
  String get orderDetails;

  /// No description provided for @items.
  ///
  /// In en, this message translates to:
  /// **'Items'**
  String get items;

  /// No description provided for @deliveryAddress.
  ///
  /// In en, this message translates to:
  /// **'Delivery address'**
  String get deliveryAddress;

  /// No description provided for @paidWith.
  ///
  /// In en, this message translates to:
  /// **'Payment'**
  String get paidWith;

  /// No description provided for @paymentPending.
  ///
  /// In en, this message translates to:
  /// **'Payment pending'**
  String get paymentPending;

  /// No description provided for @paid.
  ///
  /// In en, this message translates to:
  /// **'Paid'**
  String get paid;

  /// No description provided for @cancelOrder.
  ///
  /// In en, this message translates to:
  /// **'Cancel order'**
  String get cancelOrder;

  /// No description provided for @cancelOrderQuestion.
  ///
  /// In en, this message translates to:
  /// **'Cancel this order?'**
  String get cancelOrderQuestion;

  /// No description provided for @cancelOrderWarning.
  ///
  /// In en, this message translates to:
  /// **'Your items go back on the shelf and nothing is charged.'**
  String get cancelOrderWarning;

  /// No description provided for @keepOrder.
  ///
  /// In en, this message translates to:
  /// **'Keep order'**
  String get keepOrder;

  /// No description provided for @yesCancel.
  ///
  /// In en, this message translates to:
  /// **'Yes, cancel'**
  String get yesCancel;

  /// No description provided for @orderCancelled.
  ///
  /// In en, this message translates to:
  /// **'Order cancelled'**
  String get orderCancelled;

  /// No description provided for @cancelledReason.
  ///
  /// In en, this message translates to:
  /// **'Reason: {reason}'**
  String cancelledReason(String reason);

  /// No description provided for @rider.
  ///
  /// In en, this message translates to:
  /// **'Rider'**
  String get rider;

  /// No description provided for @statusPending.
  ///
  /// In en, this message translates to:
  /// **'Order placed'**
  String get statusPending;

  /// No description provided for @statusConfirmed.
  ///
  /// In en, this message translates to:
  /// **'Confirmed'**
  String get statusConfirmed;

  /// No description provided for @statusProcessing.
  ///
  /// In en, this message translates to:
  /// **'Being packed'**
  String get statusProcessing;

  /// No description provided for @statusShipped.
  ///
  /// In en, this message translates to:
  /// **'On the way'**
  String get statusShipped;

  /// No description provided for @statusOutForDelivery.
  ///
  /// In en, this message translates to:
  /// **'Out for delivery'**
  String get statusOutForDelivery;

  /// No description provided for @statusDelivered.
  ///
  /// In en, this message translates to:
  /// **'Delivered'**
  String get statusDelivered;

  /// No description provided for @statusCompleted.
  ///
  /// In en, this message translates to:
  /// **'Completed'**
  String get statusCompleted;

  /// No description provided for @statusCancelled.
  ///
  /// In en, this message translates to:
  /// **'Cancelled'**
  String get statusCancelled;

  /// No description provided for @statusReturned.
  ///
  /// In en, this message translates to:
  /// **'Returned'**
  String get statusReturned;

  /// No description provided for @shopOrders.
  ///
  /// In en, this message translates to:
  /// **'Customer orders'**
  String get shopOrders;

  /// No description provided for @openOrders.
  ///
  /// In en, this message translates to:
  /// **'Open'**
  String get openOrders;

  /// No description provided for @allOrders.
  ///
  /// In en, this message translates to:
  /// **'All'**
  String get allOrders;

  /// No description provided for @markConfirmed.
  ///
  /// In en, this message translates to:
  /// **'Confirm order'**
  String get markConfirmed;

  /// No description provided for @markProcessing.
  ///
  /// In en, this message translates to:
  /// **'Start packing'**
  String get markProcessing;

  /// No description provided for @markShipped.
  ///
  /// In en, this message translates to:
  /// **'Handed to rider'**
  String get markShipped;

  /// No description provided for @markOutForDelivery.
  ///
  /// In en, this message translates to:
  /// **'Out for delivery'**
  String get markOutForDelivery;

  /// No description provided for @markDelivered.
  ///
  /// In en, this message translates to:
  /// **'Delivered'**
  String get markDelivered;

  /// No description provided for @markCompleted.
  ///
  /// In en, this message translates to:
  /// **'Complete'**
  String get markCompleted;

  /// No description provided for @customer.
  ///
  /// In en, this message translates to:
  /// **'Customer'**
  String get customer;

  /// No description provided for @orderUpdated.
  ///
  /// In en, this message translates to:
  /// **'Order updated'**
  String get orderUpdated;

  /// No description provided for @quantityTimesPrice.
  ///
  /// In en, this message translates to:
  /// **'{count} × {price}'**
  String quantityTimesPrice(String count, String price);

  /// No description provided for @today.
  ///
  /// In en, this message translates to:
  /// **'Today'**
  String get today;

  /// No description provided for @shopToday.
  ///
  /// In en, this message translates to:
  /// **'The shop today'**
  String get shopToday;

  /// No description provided for @ordersToday.
  ///
  /// In en, this message translates to:
  /// **'Orders today'**
  String get ordersToday;

  /// No description provided for @salesToday.
  ///
  /// In en, this message translates to:
  /// **'Sales today'**
  String get salesToday;

  /// No description provided for @awaitingConfirmation.
  ///
  /// In en, this message translates to:
  /// **'Awaiting confirmation'**
  String get awaitingConfirmation;

  /// No description provided for @outOnTheRoad.
  ///
  /// In en, this message translates to:
  /// **'Out for delivery'**
  String get outOnTheRoad;

  /// No description provided for @last30Days.
  ///
  /// In en, this message translates to:
  /// **'Last 30 days'**
  String get last30Days;

  /// No description provided for @ordersCount.
  ///
  /// In en, this message translates to:
  /// **'{count, plural, =1{1 order} other{{count} orders}}'**
  String ordersCount(int count);

  /// No description provided for @averageOrder.
  ///
  /// In en, this message translates to:
  /// **'Average order'**
  String get averageOrder;

  /// No description provided for @topItems.
  ///
  /// In en, this message translates to:
  /// **'Best sellers'**
  String get topItems;

  /// No description provided for @stock.
  ///
  /// In en, this message translates to:
  /// **'Stock'**
  String get stock;

  /// No description provided for @lowStock.
  ///
  /// In en, this message translates to:
  /// **'Low stock'**
  String get lowStock;

  /// No description provided for @allStock.
  ///
  /// In en, this message translates to:
  /// **'All'**
  String get allStock;

  /// No description provided for @inStock.
  ///
  /// In en, this message translates to:
  /// **'{count} in stock'**
  String inStock(String count);

  /// No description provided for @reorderAt.
  ///
  /// In en, this message translates to:
  /// **'Reorder at {count}'**
  String reorderAt(String count);

  /// No description provided for @adjustStock.
  ///
  /// In en, this message translates to:
  /// **'Adjust stock'**
  String get adjustStock;

  /// No description provided for @addStock.
  ///
  /// In en, this message translates to:
  /// **'Add'**
  String get addStock;

  /// No description provided for @removeStock.
  ///
  /// In en, this message translates to:
  /// **'Remove'**
  String get removeStock;

  /// No description provided for @quantity.
  ///
  /// In en, this message translates to:
  /// **'Quantity'**
  String get quantity;

  /// No description provided for @reason.
  ///
  /// In en, this message translates to:
  /// **'Reason'**
  String get reason;

  /// No description provided for @reasonHint.
  ///
  /// In en, this message translates to:
  /// **'Counted, damaged, expired...'**
  String get reasonHint;

  /// No description provided for @reasonNewPurchase.
  ///
  /// In en, this message translates to:
  /// **'New purchase, {date}'**
  String reasonNewPurchase(String date);

  /// No description provided for @reasonShopSold.
  ///
  /// In en, this message translates to:
  /// **'Sold in shop'**
  String get reasonShopSold;

  /// No description provided for @stockUpdated.
  ///
  /// In en, this message translates to:
  /// **'Stock updated'**
  String get stockUpdated;

  /// No description provided for @noStockYet.
  ///
  /// In en, this message translates to:
  /// **'No stock recorded yet'**
  String get noStockYet;

  /// No description provided for @adjustItems.
  ///
  /// In en, this message translates to:
  /// **'Adjust items'**
  String get adjustItems;

  /// No description provided for @adjustItemsHint.
  ///
  /// In en, this message translates to:
  /// **'Short on something? Out of it? Something extra from the note? Set what will actually be delivered.'**
  String get adjustItemsHint;

  /// No description provided for @customerNote.
  ///
  /// In en, this message translates to:
  /// **'Customer note'**
  String get customerNote;

  /// No description provided for @customerNoteHint.
  ///
  /// In en, this message translates to:
  /// **'The customer wrote this when ordering - check it before packing.'**
  String get customerNoteHint;

  /// No description provided for @callCustomer.
  ///
  /// In en, this message translates to:
  /// **'Call'**
  String get callCustomer;

  /// No description provided for @addItem.
  ///
  /// In en, this message translates to:
  /// **'Add item'**
  String get addItem;

  /// No description provided for @searchToAdd.
  ///
  /// In en, this message translates to:
  /// **'Search the shop'**
  String get searchToAdd;

  /// No description provided for @addedAtTodaysPrice.
  ///
  /// In en, this message translates to:
  /// **'Added at today’s price'**
  String get addedAtTodaysPrice;

  /// No description provided for @whatWasAgreed.
  ///
  /// In en, this message translates to:
  /// **'What was agreed with the customer'**
  String get whatWasAgreed;

  /// No description provided for @whatWasAgreedHint.
  ///
  /// In en, this message translates to:
  /// **'Called, short on rice, added sugar...'**
  String get whatWasAgreedHint;

  /// No description provided for @saveDelivery.
  ///
  /// In en, this message translates to:
  /// **'Save delivery list'**
  String get saveDelivery;

  /// No description provided for @deliveryAdjusted.
  ///
  /// In en, this message translates to:
  /// **'Delivery list saved'**
  String get deliveryAdjusted;

  /// No description provided for @willBeRemoved.
  ///
  /// In en, this message translates to:
  /// **'Will be removed'**
  String get willBeRemoved;

  /// No description provided for @adjustedNotice.
  ///
  /// In en, this message translates to:
  /// **'This order was adjusted by the shop. See the history below.'**
  String get adjustedNotice;

  /// No description provided for @offersForYou.
  ///
  /// In en, this message translates to:
  /// **'Offers for you'**
  String get offersForYou;

  /// No description provided for @chooseSize.
  ///
  /// In en, this message translates to:
  /// **'Choose a size'**
  String get chooseSize;

  /// No description provided for @navHome.
  ///
  /// In en, this message translates to:
  /// **'Home'**
  String get navHome;

  /// No description provided for @navOrders.
  ///
  /// In en, this message translates to:
  /// **'Orders'**
  String get navOrders;

  /// No description provided for @navOffers.
  ///
  /// In en, this message translates to:
  /// **'Offers'**
  String get navOffers;

  /// No description provided for @navMore.
  ///
  /// In en, this message translates to:
  /// **'More'**
  String get navMore;

  /// No description provided for @offers.
  ///
  /// In en, this message translates to:
  /// **'Offers'**
  String get offers;

  /// No description provided for @noOffersNow.
  ///
  /// In en, this message translates to:
  /// **'No offers right now'**
  String get noOffersNow;

  /// No description provided for @noOffersNowHint.
  ///
  /// In en, this message translates to:
  /// **'Check back soon - the shop puts things on offer often.'**
  String get noOffersNowHint;

  /// No description provided for @codeCopied.
  ///
  /// In en, this message translates to:
  /// **'Code {code} copied - paste it at checkout'**
  String codeCopied(String code);

  /// No description provided for @welcomeTitle.
  ///
  /// In en, this message translates to:
  /// **'Welcome'**
  String get welcomeTitle;

  /// No description provided for @welcomeHint.
  ///
  /// In en, this message translates to:
  /// **'Enter the code of the shop you buy from. You only do this once.'**
  String get welcomeHint;

  /// No description provided for @openShop.
  ///
  /// In en, this message translates to:
  /// **'Open shop'**
  String get openShop;

  /// No description provided for @shopNotFound.
  ///
  /// In en, this message translates to:
  /// **'No shop with that code'**
  String get shopNotFound;

  /// No description provided for @createAccount.
  ///
  /// In en, this message translates to:
  /// **'Create account'**
  String get createAccount;

  /// No description provided for @signInOrCreate.
  ///
  /// In en, this message translates to:
  /// **'Sign in or create an account'**
  String get signInOrCreate;

  /// No description provided for @signInToOrder.
  ///
  /// In en, this message translates to:
  /// **'Sign in to order'**
  String get signInToOrder;

  /// No description provided for @signInToOrderHint.
  ///
  /// In en, this message translates to:
  /// **'Your basket is kept. Sign in or create an account to place the order.'**
  String get signInToOrderHint;

  /// No description provided for @signInToSeeOrders.
  ///
  /// In en, this message translates to:
  /// **'Sign in to see your orders'**
  String get signInToSeeOrders;

  /// No description provided for @signInToSeeOrdersHint.
  ///
  /// In en, this message translates to:
  /// **'Your orders and their delivery status appear here once you have an account.'**
  String get signInToSeeOrdersHint;

  /// No description provided for @browsingAsGuest.
  ///
  /// In en, this message translates to:
  /// **'You are browsing without an account'**
  String get browsingAsGuest;

  /// No description provided for @browsingAsGuestHint.
  ///
  /// In en, this message translates to:
  /// **'Create one when you order - it takes a minute.'**
  String get browsingAsGuestHint;

  /// No description provided for @phoneOrEmail.
  ///
  /// In en, this message translates to:
  /// **'Phone number or email'**
  String get phoneOrEmail;

  /// No description provided for @enterPhoneOrEmail.
  ///
  /// In en, this message translates to:
  /// **'Enter your phone number or email'**
  String get enterPhoneOrEmail;

  /// No description provided for @phoneEmailOrUserName.
  ///
  /// In en, this message translates to:
  /// **'Phone, email or user name'**
  String get phoneEmailOrUserName;

  /// No description provided for @fullName.
  ///
  /// In en, this message translates to:
  /// **'Your name'**
  String get fullName;

  /// No description provided for @enterYourName.
  ///
  /// In en, this message translates to:
  /// **'Enter your name'**
  String get enterYourName;

  /// No description provided for @passwordHint.
  ///
  /// In en, this message translates to:
  /// **'At least 8 characters, with a letter and a number'**
  String get passwordHint;

  /// No description provided for @newHere.
  ///
  /// In en, this message translates to:
  /// **'New here?'**
  String get newHere;

  /// No description provided for @haveAccount.
  ///
  /// In en, this message translates to:
  /// **'Already have an account?'**
  String get haveAccount;

  /// No description provided for @continueWithGoogle.
  ///
  /// In en, this message translates to:
  /// **'Continue with Google'**
  String get continueWithGoogle;

  /// No description provided for @or.
  ///
  /// In en, this message translates to:
  /// **'or'**
  String get or;

  /// No description provided for @confirmEmail.
  ///
  /// In en, this message translates to:
  /// **'Confirm your email'**
  String get confirmEmail;

  /// No description provided for @codeSentTo.
  ///
  /// In en, this message translates to:
  /// **'We sent a 6-digit code to {target}'**
  String codeSentTo(String target);

  /// No description provided for @enterCode.
  ///
  /// In en, this message translates to:
  /// **'Enter the code'**
  String get enterCode;

  /// No description provided for @verify.
  ///
  /// In en, this message translates to:
  /// **'Verify'**
  String get verify;

  /// No description provided for @resendCode.
  ///
  /// In en, this message translates to:
  /// **'Send again'**
  String get resendCode;

  /// No description provided for @codeSent.
  ///
  /// In en, this message translates to:
  /// **'Code sent'**
  String get codeSent;

  /// No description provided for @emailConfirmed.
  ///
  /// In en, this message translates to:
  /// **'Email confirmed'**
  String get emailConfirmed;

  /// No description provided for @later.
  ///
  /// In en, this message translates to:
  /// **'Later'**
  String get later;

  /// No description provided for @testCode.
  ///
  /// In en, this message translates to:
  /// **'Test build - your code is {code}'**
  String testCode(String code);

  /// No description provided for @welcomeBack.
  ///
  /// In en, this message translates to:
  /// **'Welcome back, {name}'**
  String welcomeBack(String name);

  /// No description provided for @accountCreated.
  ///
  /// In en, this message translates to:
  /// **'Account created'**
  String get accountCreated;

  /// No description provided for @team.
  ///
  /// In en, this message translates to:
  /// **'Team'**
  String get team;

  /// No description provided for @teamHint.
  ///
  /// In en, this message translates to:
  /// **'People who work in the shop and what they may do.'**
  String get teamHint;

  /// No description provided for @addTeamMember.
  ///
  /// In en, this message translates to:
  /// **'Add team member'**
  String get addTeamMember;

  /// No description provided for @noTeamYet.
  ///
  /// In en, this message translates to:
  /// **'No team members yet'**
  String get noTeamYet;

  /// No description provided for @noTeamYetHint.
  ///
  /// In en, this message translates to:
  /// **'Add the people who take orders and manage stock.'**
  String get noTeamYetHint;

  /// No description provided for @userName.
  ///
  /// In en, this message translates to:
  /// **'User name'**
  String get userName;

  /// No description provided for @enterUserName.
  ///
  /// In en, this message translates to:
  /// **'Enter a user name'**
  String get enterUserName;

  /// No description provided for @role.
  ///
  /// In en, this message translates to:
  /// **'Role'**
  String get role;

  /// No description provided for @chooseRole.
  ///
  /// In en, this message translates to:
  /// **'Choose a role'**
  String get chooseRole;

  /// No description provided for @homeBranch.
  ///
  /// In en, this message translates to:
  /// **'Home branch'**
  String get homeBranch;

  /// No description provided for @everyBranch.
  ///
  /// In en, this message translates to:
  /// **'Every branch'**
  String get everyBranch;

  /// No description provided for @teamMemberAdded.
  ///
  /// In en, this message translates to:
  /// **'{name} added'**
  String teamMemberAdded(String name);

  /// No description provided for @inactive.
  ///
  /// In en, this message translates to:
  /// **'Inactive'**
  String get inactive;

  /// No description provided for @email.
  ///
  /// In en, this message translates to:
  /// **'Email'**
  String get email;

  /// No description provided for @guest.
  ///
  /// In en, this message translates to:
  /// **'Guest'**
  String get guest;

  /// No description provided for @personName.
  ///
  /// In en, this message translates to:
  /// **'Name'**
  String get personName;

  /// No description provided for @yourMobileNumber.
  ///
  /// In en, this message translates to:
  /// **'Your mobile number'**
  String get yourMobileNumber;

  /// No description provided for @mobileNumberHint.
  ///
  /// In en, this message translates to:
  /// **'The shop calls this number about your order. Asked once.'**
  String get mobileNumberHint;

  /// No description provided for @enterMobileNumber.
  ///
  /// In en, this message translates to:
  /// **'Enter your mobile number'**
  String get enterMobileNumber;

  /// No description provided for @mobileNumberSaved.
  ///
  /// In en, this message translates to:
  /// **'Mobile number saved'**
  String get mobileNumberSaved;

  /// No description provided for @waitingToConfirm.
  ///
  /// In en, this message translates to:
  /// **'{count} waiting for confirmation'**
  String waitingToConfirm(int count);

  /// No description provided for @nothingWaiting.
  ///
  /// In en, this message translates to:
  /// **'Nothing waiting'**
  String get nothingWaiting;

  /// No description provided for @due.
  ///
  /// In en, this message translates to:
  /// **'Due'**
  String get due;

  /// No description provided for @dueAmount.
  ///
  /// In en, this message translates to:
  /// **'Due {amount}'**
  String dueAmount(String amount);

  /// No description provided for @moneyDue.
  ///
  /// In en, this message translates to:
  /// **'Money due'**
  String get moneyDue;

  /// No description provided for @paymentDue.
  ///
  /// In en, this message translates to:
  /// **'Payment due - paid later'**
  String get paymentDue;

  /// No description provided for @cashCollectedQuestion.
  ///
  /// In en, this message translates to:
  /// **'Was the cash collected?'**
  String get cashCollectedQuestion;

  /// No description provided for @cashCollectedHint.
  ///
  /// In en, this message translates to:
  /// **'If the customer pays later, the order stays on the Due list until you mark it paid.'**
  String get cashCollectedHint;

  /// No description provided for @collected.
  ///
  /// In en, this message translates to:
  /// **'Collected'**
  String get collected;

  /// No description provided for @payLater.
  ///
  /// In en, this message translates to:
  /// **'Pay later'**
  String get payLater;

  /// No description provided for @markPaid.
  ///
  /// In en, this message translates to:
  /// **'Mark as paid'**
  String get markPaid;

  /// No description provided for @markedPaid.
  ///
  /// In en, this message translates to:
  /// **'Marked as paid'**
  String get markedPaid;

  /// No description provided for @currentOffers.
  ///
  /// In en, this message translates to:
  /// **'Current offers'**
  String get currentOffers;

  /// No description provided for @reducedPrices.
  ///
  /// In en, this message translates to:
  /// **'Reduced prices'**
  String get reducedPrices;

  /// No description provided for @endsOn.
  ///
  /// In en, this message translates to:
  /// **'Ends {date}'**
  String endsOn(String date);

  /// No description provided for @off.
  ///
  /// In en, this message translates to:
  /// **'off'**
  String get off;

  /// No description provided for @partlyPaid.
  ///
  /// In en, this message translates to:
  /// **'Partly paid'**
  String get partlyPaid;

  /// No description provided for @paidOf.
  ///
  /// In en, this message translates to:
  /// **'Paid {paid} of {total}'**
  String paidOf(String paid, String total);

  /// No description provided for @recordPayment.
  ///
  /// In en, this message translates to:
  /// **'Record payment'**
  String get recordPayment;

  /// No description provided for @amountReceived.
  ///
  /// In en, this message translates to:
  /// **'Amount received'**
  String get amountReceived;

  /// No description provided for @allOfIt.
  ///
  /// In en, this message translates to:
  /// **'All of it'**
  String get allOfIt;

  /// No description provided for @nothingNow.
  ///
  /// In en, this message translates to:
  /// **'Nothing now'**
  String get nothingNow;

  /// No description provided for @paymentRecorded.
  ///
  /// In en, this message translates to:
  /// **'Payment recorded'**
  String get paymentRecorded;

  /// No description provided for @handingOver.
  ///
  /// In en, this message translates to:
  /// **'Handing over'**
  String get handingOver;

  /// No description provided for @anythingBack.
  ///
  /// In en, this message translates to:
  /// **'Did anything come back?'**
  String get anythingBack;

  /// No description provided for @anythingBackHint.
  ///
  /// In en, this message translates to:
  /// **'Set how much of each item the customer did not keep.'**
  String get anythingBackHint;

  /// No description provided for @cameBack.
  ///
  /// In en, this message translates to:
  /// **'came back'**
  String get cameBack;

  /// No description provided for @kept.
  ///
  /// In en, this message translates to:
  /// **'kept'**
  String get kept;

  /// No description provided for @newTotalAbout.
  ///
  /// In en, this message translates to:
  /// **'New total about {amount}'**
  String newTotalAbout(String amount);

  /// No description provided for @cashCollectedNow.
  ///
  /// In en, this message translates to:
  /// **'Cash collected now'**
  String get cashCollectedNow;

  /// No description provided for @confirmDelivery.
  ///
  /// In en, this message translates to:
  /// **'Confirm delivery'**
  String get confirmDelivery;

  /// No description provided for @itemsCameBack.
  ///
  /// In en, this message translates to:
  /// **'Items came back'**
  String get itemsCameBack;

  /// No description provided for @returnRecorded.
  ///
  /// In en, this message translates to:
  /// **'Return recorded'**
  String get returnRecorded;

  /// No description provided for @returnReasonHint.
  ///
  /// In en, this message translates to:
  /// **'Why - did not want it, wrong size...'**
  String get returnReasonHint;

  /// No description provided for @everythingBack.
  ///
  /// In en, this message translates to:
  /// **'Everything came back - the order becomes a return.'**
  String get everythingBack;

  /// No description provided for @payOnlineSoon.
  ///
  /// In en, this message translates to:
  /// **'Coming soon'**
  String get payOnlineSoon;

  /// No description provided for @refundNote.
  ///
  /// In en, this message translates to:
  /// **'The customer is owed a refund - see the history.'**
  String get refundNote;

  /// No description provided for @shopSetup.
  ///
  /// In en, this message translates to:
  /// **'Shop setup'**
  String get shopSetup;

  /// No description provided for @shopSetupHint.
  ///
  /// In en, this message translates to:
  /// **'Categories, items, stock and prices.'**
  String get shopSetupHint;

  /// No description provided for @gettingStarted.
  ///
  /// In en, this message translates to:
  /// **'Getting started'**
  String get gettingStarted;

  /// No description provided for @stepCategories.
  ///
  /// In en, this message translates to:
  /// **'Add categories'**
  String get stepCategories;

  /// No description provided for @stepUnits.
  ///
  /// In en, this message translates to:
  /// **'Add units'**
  String get stepUnits;

  /// No description provided for @stepItems.
  ///
  /// In en, this message translates to:
  /// **'Add items'**
  String get stepItems;

  /// No description provided for @stepStock.
  ///
  /// In en, this message translates to:
  /// **'Enter opening stock'**
  String get stepStock;

  /// No description provided for @stepDone.
  ///
  /// In en, this message translates to:
  /// **'Done'**
  String get stepDone;

  /// No description provided for @categories.
  ///
  /// In en, this message translates to:
  /// **'Categories'**
  String get categories;

  /// No description provided for @brandsAndUnits.
  ///
  /// In en, this message translates to:
  /// **'Brands & units'**
  String get brandsAndUnits;

  /// No description provided for @brands.
  ///
  /// In en, this message translates to:
  /// **'Brands'**
  String get brands;

  /// No description provided for @units.
  ///
  /// In en, this message translates to:
  /// **'Units'**
  String get units;

  /// No description provided for @uploadItems.
  ///
  /// In en, this message translates to:
  /// **'Upload items (Excel)'**
  String get uploadItems;

  /// No description provided for @uploadItemsHint.
  ///
  /// In en, this message translates to:
  /// **'Fill one sheet for the whole shelf - items, categories, stock.'**
  String get uploadItemsHint;

  /// No description provided for @todaysPrices.
  ///
  /// In en, this message translates to:
  /// **'Today\'s prices (Excel)'**
  String get todaysPrices;

  /// No description provided for @todaysPricesHint.
  ///
  /// In en, this message translates to:
  /// **'Download, change the prices that moved, upload. Every morning.'**
  String get todaysPricesHint;

  /// No description provided for @openingStock.
  ///
  /// In en, this message translates to:
  /// **'Opening stock'**
  String get openingStock;

  /// No description provided for @openingStockHint.
  ///
  /// In en, this message translates to:
  /// **'What is on the shelf today, counted once.'**
  String get openingStockHint;

  /// No description provided for @addCategory.
  ///
  /// In en, this message translates to:
  /// **'Add category'**
  String get addCategory;

  /// No description provided for @editCategory.
  ///
  /// In en, this message translates to:
  /// **'Edit category'**
  String get editCategory;

  /// No description provided for @parentCategory.
  ///
  /// In en, this message translates to:
  /// **'Parent category'**
  String get parentCategory;

  /// No description provided for @noParent.
  ///
  /// In en, this message translates to:
  /// **'None (top level)'**
  String get noParent;

  /// No description provided for @imageUrl.
  ///
  /// In en, this message translates to:
  /// **'Picture link'**
  String get imageUrl;

  /// No description provided for @addBrand.
  ///
  /// In en, this message translates to:
  /// **'Add brand'**
  String get addBrand;

  /// No description provided for @addUnit.
  ///
  /// In en, this message translates to:
  /// **'Add unit'**
  String get addUnit;

  /// No description provided for @shortName.
  ///
  /// In en, this message translates to:
  /// **'Short name'**
  String get shortName;

  /// No description provided for @decimalPlaces.
  ///
  /// In en, this message translates to:
  /// **'Decimals'**
  String get decimalPlaces;

  /// No description provided for @decimalsHint.
  ///
  /// In en, this message translates to:
  /// **'0 for pieces, 3 for kg / litre'**
  String get decimalsHint;

  /// No description provided for @newItem.
  ///
  /// In en, this message translates to:
  /// **'New item'**
  String get newItem;

  /// No description provided for @editItem.
  ///
  /// In en, this message translates to:
  /// **'Edit item'**
  String get editItem;

  /// No description provided for @searchItems.
  ///
  /// In en, this message translates to:
  /// **'Search items'**
  String get searchItems;

  /// No description provided for @scanBarcode.
  ///
  /// In en, this message translates to:
  /// **'Scan barcode'**
  String get scanBarcode;

  /// No description provided for @scanHint.
  ///
  /// In en, this message translates to:
  /// **'Point the camera at the barcode'**
  String get scanHint;

  /// No description provided for @typeTheNumber.
  ///
  /// In en, this message translates to:
  /// **'Type the number'**
  String get typeTheNumber;

  /// No description provided for @barcode.
  ///
  /// In en, this message translates to:
  /// **'Barcode'**
  String get barcode;

  /// No description provided for @itemCodeLabel.
  ///
  /// In en, this message translates to:
  /// **'Item code'**
  String get itemCodeLabel;

  /// No description provided for @itemCodeHint.
  ///
  /// In en, this message translates to:
  /// **'Issued by the shop, cannot be changed'**
  String get itemCodeHint;

  /// No description provided for @brand.
  ///
  /// In en, this message translates to:
  /// **'Brand'**
  String get brand;

  /// No description provided for @unit.
  ///
  /// In en, this message translates to:
  /// **'Unit'**
  String get unit;

  /// No description provided for @noBrand.
  ///
  /// In en, this message translates to:
  /// **'No brand'**
  String get noBrand;

  /// No description provided for @purchasePrice.
  ///
  /// In en, this message translates to:
  /// **'Purchase price'**
  String get purchasePrice;

  /// No description provided for @sellingPrice.
  ///
  /// In en, this message translates to:
  /// **'Selling price'**
  String get sellingPrice;

  /// No description provided for @mrpLabel.
  ///
  /// In en, this message translates to:
  /// **'MRP'**
  String get mrpLabel;

  /// No description provided for @taxPercent.
  ///
  /// In en, this message translates to:
  /// **'Tax %'**
  String get taxPercent;

  /// No description provided for @sellableOnline.
  ///
  /// In en, this message translates to:
  /// **'Sell in the app'**
  String get sellableOnline;

  /// No description provided for @sellableOnlineHint.
  ///
  /// In en, this message translates to:
  /// **'Off keeps it in the shop but hides it from customers.'**
  String get sellableOnlineHint;

  /// No description provided for @reorderLevel.
  ///
  /// In en, this message translates to:
  /// **'Low-stock level'**
  String get reorderLevel;

  /// No description provided for @activeItem.
  ///
  /// In en, this message translates to:
  /// **'Active'**
  String get activeItem;

  /// No description provided for @openingQuantity.
  ///
  /// In en, this message translates to:
  /// **'Opening quantity'**
  String get openingQuantity;

  /// No description provided for @openingQuantityHint.
  ///
  /// In en, this message translates to:
  /// **'What is on the shelf now; goes into stock when you save.'**
  String get openingQuantityHint;

  /// No description provided for @itemSaved.
  ///
  /// In en, this message translates to:
  /// **'Item saved'**
  String get itemSaved;

  /// No description provided for @categorySaved.
  ///
  /// In en, this message translates to:
  /// **'Category saved'**
  String get categorySaved;

  /// No description provided for @brandSaved.
  ///
  /// In en, this message translates to:
  /// **'Brand saved'**
  String get brandSaved;

  /// No description provided for @unitSaved.
  ///
  /// In en, this message translates to:
  /// **'Unit saved'**
  String get unitSaved;

  /// No description provided for @priceHistory.
  ///
  /// In en, this message translates to:
  /// **'Price history'**
  String get priceHistory;

  /// No description provided for @noPriceChanges.
  ///
  /// In en, this message translates to:
  /// **'No price changes yet'**
  String get noPriceChanges;

  /// No description provided for @fromSheet.
  ///
  /// In en, this message translates to:
  /// **'sheet'**
  String get fromSheet;

  /// No description provided for @byHand.
  ///
  /// In en, this message translates to:
  /// **'by hand'**
  String get byHand;

  /// No description provided for @notFoundAddIt.
  ///
  /// In en, this message translates to:
  /// **'No item has this barcode - add it?'**
  String get notFoundAddIt;

  /// No description provided for @isItOneOfThese.
  ///
  /// In en, this message translates to:
  /// **'Is it one of these?'**
  String get isItOneOfThese;

  /// No description provided for @scannedPackIs.
  ///
  /// In en, this message translates to:
  /// **'The pack reads: {name}'**
  String scannedPackIs(String name);

  /// No description provided for @noneOfTheseNewItem.
  ///
  /// In en, this message translates to:
  /// **'None of these - new item'**
  String get noneOfTheseNewItem;

  /// No description provided for @withBarcode.
  ///
  /// In en, this message translates to:
  /// **'Barcode added'**
  String get withBarcode;

  /// No description provided for @noBarcodeYet.
  ///
  /// In en, this message translates to:
  /// **'No barcode yet'**
  String get noBarcodeYet;

  /// No description provided for @draftFromReference.
  ///
  /// In en, this message translates to:
  /// **'Filled in from the reference list - check before saving'**
  String get draftFromReference;

  /// No description provided for @downloadTemplate.
  ///
  /// In en, this message translates to:
  /// **'Download the sheet'**
  String get downloadTemplate;

  /// No description provided for @downloadPriceSheet.
  ///
  /// In en, this message translates to:
  /// **'Download today\'s price sheet'**
  String get downloadPriceSheet;

  /// No description provided for @chooseFile.
  ///
  /// In en, this message translates to:
  /// **'Choose the filled sheet'**
  String get chooseFile;

  /// No description provided for @uploading.
  ///
  /// In en, this message translates to:
  /// **'Uploading…'**
  String get uploading;

  /// No description provided for @sheetResult.
  ///
  /// In en, this message translates to:
  /// **'Result'**
  String get sheetResult;

  /// No description provided for @uploadItemsSteps.
  ///
  /// In en, this message translates to:
  /// **'1. Download the sheet. 2. Fill one row per item in Excel or Google Sheets - the Help tab explains each column. 3. Upload it here. Rows with mistakes are listed; fix them and upload again.'**
  String get uploadItemsSteps;

  /// No description provided for @pricesSteps.
  ///
  /// In en, this message translates to:
  /// **'1. Download - it comes filled with every item and today\'s price. 2. Change only the prices that moved. 3. Upload. Untouched rows are skipped; every change is kept in the item\'s price history.'**
  String get pricesSteps;

  /// No description provided for @warehouse.
  ///
  /// In en, this message translates to:
  /// **'Warehouse'**
  String get warehouse;

  /// No description provided for @addLine.
  ///
  /// In en, this message translates to:
  /// **'Add a line'**
  String get addLine;

  /// No description provided for @rate.
  ///
  /// In en, this message translates to:
  /// **'Rate'**
  String get rate;

  /// No description provided for @postOpeningStock.
  ///
  /// In en, this message translates to:
  /// **'Post opening stock'**
  String get postOpeningStock;

  /// No description provided for @openingStockPosted.
  ///
  /// In en, this message translates to:
  /// **'Opening stock posted'**
  String get openingStockPosted;

  /// No description provided for @nothingToPost.
  ///
  /// In en, this message translates to:
  /// **'Add at least one item'**
  String get nothingToPost;

  /// No description provided for @sheetShared.
  ///
  /// In en, this message translates to:
  /// **'Sheet ready - save or share it'**
  String get sheetShared;

  /// No description provided for @rowsCreated.
  ///
  /// In en, this message translates to:
  /// **'{count} created'**
  String rowsCreated(int count);

  /// No description provided for @rowsUpdated.
  ///
  /// In en, this message translates to:
  /// **'{count} updated'**
  String rowsUpdated(int count);

  /// No description provided for @rowsUnchanged.
  ///
  /// In en, this message translates to:
  /// **'{count} unchanged'**
  String rowsUnchanged(int count);

  /// No description provided for @rowsFailed.
  ///
  /// In en, this message translates to:
  /// **'{count} could not be read'**
  String rowsFailed(int count);

  /// No description provided for @stockLinesPosted.
  ///
  /// In en, this message translates to:
  /// **'{count} stock lines posted'**
  String stockLinesPosted(int count);

  /// No description provided for @rowLabel.
  ///
  /// In en, this message translates to:
  /// **'Row {row}'**
  String rowLabel(int row);

  /// No description provided for @countOf.
  ///
  /// In en, this message translates to:
  /// **'{done} of {total}'**
  String countOf(int done, int total);

  /// No description provided for @save.
  ///
  /// In en, this message translates to:
  /// **'Save'**
  String get save;

  /// No description provided for @priceLabel.
  ///
  /// In en, this message translates to:
  /// **'Price'**
  String get priceLabel;

  /// No description provided for @nameEnglish.
  ///
  /// In en, this message translates to:
  /// **'Name (English)'**
  String get nameEnglish;

  /// No description provided for @nameBangla.
  ///
  /// In en, this message translates to:
  /// **'Name (Bangla)'**
  String get nameBangla;

  /// No description provided for @shortNameBangla.
  ///
  /// In en, this message translates to:
  /// **'Short name (Bangla)'**
  String get shortNameBangla;

  /// No description provided for @suggestedName.
  ///
  /// In en, this message translates to:
  /// **'Suggested - change it if it is not right'**
  String get suggestedName;

  /// No description provided for @editBrand.
  ///
  /// In en, this message translates to:
  /// **'Edit brand'**
  String get editBrand;

  /// No description provided for @editUnit.
  ///
  /// In en, this message translates to:
  /// **'Edit unit'**
  String get editUnit;

  /// No description provided for @wholeUnits.
  ///
  /// In en, this message translates to:
  /// **'whole'**
  String get wholeUnits;

  /// No description provided for @common.
  ///
  /// In en, this message translates to:
  /// **'Common'**
  String get common;

  /// No description provided for @commonCannotChange.
  ///
  /// In en, this message translates to:
  /// **'Common to every shop - it cannot be changed here'**
  String get commonCannotChange;

  /// No description provided for @decimalsTag.
  ///
  /// In en, this message translates to:
  /// **'{count} decimals'**
  String decimalsTag(int count);

  /// No description provided for @shownInApp.
  ///
  /// In en, this message translates to:
  /// **'Shown in app'**
  String get shownInApp;

  /// No description provided for @shownInAppHint.
  ///
  /// In en, this message translates to:
  /// **'Customers can see and buy it.'**
  String get shownInAppHint;

  /// No description provided for @hiddenFromApp.
  ///
  /// In en, this message translates to:
  /// **'In store only'**
  String get hiddenFromApp;

  /// No description provided for @hiddenFromAppHint.
  ///
  /// In en, this message translates to:
  /// **'Customers do not see it; the shop still sells it at the counter.'**
  String get hiddenFromAppHint;

  /// No description provided for @itemActive.
  ///
  /// In en, this message translates to:
  /// **'Active'**
  String get itemActive;

  /// No description provided for @itemActiveHint.
  ///
  /// In en, this message translates to:
  /// **'On the shelf and in stock lists.'**
  String get itemActiveHint;

  /// No description provided for @itemInactive.
  ///
  /// In en, this message translates to:
  /// **'Inactive'**
  String get itemInactive;

  /// No description provided for @itemInactiveHint.
  ///
  /// In en, this message translates to:
  /// **'Hidden everywhere until switched back on.'**
  String get itemInactiveHint;

  /// No description provided for @invoice.
  ///
  /// In en, this message translates to:
  /// **'Invoice'**
  String get invoice;

  /// No description provided for @printInvoice.
  ///
  /// In en, this message translates to:
  /// **'Print'**
  String get printInvoice;

  /// No description provided for @shareInvoice.
  ///
  /// In en, this message translates to:
  /// **'Share'**
  String get shareInvoice;

  /// No description provided for @invoiceHint.
  ///
  /// In en, this message translates to:
  /// **'Goes with the rider; the customer gets a copy.'**
  String get invoiceHint;

  /// No description provided for @invoiceReady.
  ///
  /// In en, this message translates to:
  /// **'Invoice ready'**
  String get invoiceReady;

  /// No description provided for @emailInvoices.
  ///
  /// In en, this message translates to:
  /// **'Email me my invoices'**
  String get emailInvoices;

  /// No description provided for @emailInvoicesHint.
  ///
  /// In en, this message translates to:
  /// **'Sent to {email} as a PDF when an order goes out'**
  String emailInvoicesHint(String email);

  /// No description provided for @emailInvoicesOn.
  ///
  /// In en, this message translates to:
  /// **'Invoices will be emailed'**
  String get emailInvoicesOn;

  /// No description provided for @emailInvoicesOff.
  ///
  /// In en, this message translates to:
  /// **'Invoice email turned off'**
  String get emailInvoicesOff;

  /// No description provided for @notifications.
  ///
  /// In en, this message translates to:
  /// **'Notifications'**
  String get notifications;

  /// No description provided for @notificationsStaffHint.
  ///
  /// In en, this message translates to:
  /// **'A buzz the moment an order comes in'**
  String get notificationsStaffHint;

  /// No description provided for @notificationsCustomerHint.
  ///
  /// In en, this message translates to:
  /// **'Hear when your order is confirmed, on its way, delivered'**
  String get notificationsCustomerHint;

  /// No description provided for @notificationsOn.
  ///
  /// In en, this message translates to:
  /// **'Notifications on'**
  String get notificationsOn;

  /// No description provided for @notificationsOff.
  ///
  /// In en, this message translates to:
  /// **'Notifications off'**
  String get notificationsOff;

  /// No description provided for @notificationsBlocked.
  ///
  /// In en, this message translates to:
  /// **'The phone is blocking notifications for this app - allow them in Settings'**
  String get notificationsBlocked;

  /// No description provided for @notificationsBlockedWeb.
  ///
  /// In en, this message translates to:
  /// **'Notifications are blocked for this site. iPhone: Settings → Notifications → Dokan → Allow (the app must be added to the Home Screen). Computer: click the lock icon next to the address and set Notifications to Allow. Private/Incognito windows never allow them.'**
  String get notificationsBlockedWeb;

  /// No description provided for @orderSound.
  ///
  /// In en, this message translates to:
  /// **'New order sound'**
  String get orderSound;

  /// No description provided for @orderSoundHint.
  ///
  /// In en, this message translates to:
  /// **'Plays the moment an order comes in, even with the app closed'**
  String get orderSoundHint;

  /// No description provided for @orderSoundOff.
  ///
  /// In en, this message translates to:
  /// **'Sound off'**
  String get orderSoundOff;

  /// No description provided for @playSound.
  ///
  /// In en, this message translates to:
  /// **'Play'**
  String get playSound;

  /// No description provided for @useThisSound.
  ///
  /// In en, this message translates to:
  /// **'Use this sound'**
  String get useThisSound;

  /// No description provided for @soundAlarm.
  ///
  /// In en, this message translates to:
  /// **'Loud alarm (for a busy counter)'**
  String get soundAlarm;

  /// No description provided for @soundChime.
  ///
  /// In en, this message translates to:
  /// **'Bell chime'**
  String get soundChime;

  /// No description provided for @soundDoorbell.
  ///
  /// In en, this message translates to:
  /// **'Doorbell'**
  String get soundDoorbell;

  /// No description provided for @soundRegister.
  ///
  /// In en, this message translates to:
  /// **'Cash register'**
  String get soundRegister;

  /// No description provided for @soundVoiceEn.
  ///
  /// In en, this message translates to:
  /// **'Voice - \"Please check new order\"'**
  String get soundVoiceEn;

  /// No description provided for @soundVoiceBn.
  ///
  /// In en, this message translates to:
  /// **'Voice - \"নতুন অর্ডার এসেছে চেক করুন\"'**
  String get soundVoiceBn;

  /// No description provided for @soundOff.
  ///
  /// In en, this message translates to:
  /// **'Off'**
  String get soundOff;

  /// No description provided for @filters.
  ///
  /// In en, this message translates to:
  /// **'Filters'**
  String get filters;

  /// No description provided for @subCategories.
  ///
  /// In en, this message translates to:
  /// **'Sub-categories'**
  String get subCategories;

  /// No description provided for @clearFilters.
  ///
  /// In en, this message translates to:
  /// **'Clear'**
  String get clearFilters;

  /// No description provided for @showProducts.
  ///
  /// In en, this message translates to:
  /// **'Show products'**
  String get showProducts;

  /// No description provided for @categoryShown.
  ///
  /// In en, this message translates to:
  /// **'Shown in shop'**
  String get categoryShown;

  /// No description provided for @categoryHidden.
  ///
  /// In en, this message translates to:
  /// **'Hidden from shop'**
  String get categoryHidden;

  /// No description provided for @subCategoryCount.
  ///
  /// In en, this message translates to:
  /// **'{count, plural, =1{1 sub-category} other{{count} sub-categories}}'**
  String subCategoryCount(int count);

  /// No description provided for @productsFound.
  ///
  /// In en, this message translates to:
  /// **'{count, plural, =0{No products} =1{1 product} other{{count} products}}'**
  String productsFound(int count);

  /// No description provided for @searchBrands.
  ///
  /// In en, this message translates to:
  /// **'Search brands'**
  String get searchBrands;

  /// No description provided for @showAllCount.
  ///
  /// In en, this message translates to:
  /// **'Show all {count}'**
  String showAllCount(int count);

  /// No description provided for @showProductsCount.
  ///
  /// In en, this message translates to:
  /// **'Show products ({count} filters)'**
  String showProductsCount(int count);

  /// No description provided for @itemPicture.
  ///
  /// In en, this message translates to:
  /// **'Picture'**
  String get itemPicture;

  /// No description provided for @takePhoto.
  ///
  /// In en, this message translates to:
  /// **'Take photo'**
  String get takePhoto;

  /// No description provided for @choosePicture.
  ///
  /// In en, this message translates to:
  /// **'Choose picture'**
  String get choosePicture;

  /// No description provided for @removePicture.
  ///
  /// In en, this message translates to:
  /// **'Remove picture'**
  String get removePicture;

  /// No description provided for @pictureStored.
  ///
  /// In en, this message translates to:
  /// **'Picture saved'**
  String get pictureStored;

  /// No description provided for @comingSoon.
  ///
  /// In en, this message translates to:
  /// **'Coming soon'**
  String get comingSoon;

  /// No description provided for @callShop.
  ///
  /// In en, this message translates to:
  /// **'Call the shop'**
  String get callShop;

  /// No description provided for @appVersion.
  ///
  /// In en, this message translates to:
  /// **'Version {version}'**
  String appVersion(String version);

  /// No description provided for @updateReady.
  ///
  /// In en, this message translates to:
  /// **'Dokan {version} is ready'**
  String updateReady(String version);

  /// No description provided for @updateYouHave.
  ///
  /// In en, this message translates to:
  /// **'You have {version}'**
  String updateYouHave(String version);

  /// No description provided for @updateRequired.
  ///
  /// In en, this message translates to:
  /// **'This version no longer works with the shop. Please update to continue.'**
  String get updateRequired;

  /// No description provided for @whatsNew.
  ///
  /// In en, this message translates to:
  /// **'What\'s new'**
  String get whatsNew;

  /// No description provided for @updateNow.
  ///
  /// In en, this message translates to:
  /// **'Update now'**
  String get updateNow;

  /// No description provided for @install.
  ///
  /// In en, this message translates to:
  /// **'Install'**
  String get install;

  /// No description provided for @downloading.
  ///
  /// In en, this message translates to:
  /// **'Downloading… {percent}%'**
  String downloading(String percent);

  /// No description provided for @openingInstaller.
  ///
  /// In en, this message translates to:
  /// **'Opening the installer…'**
  String get openingInstaller;

  /// No description provided for @updateFailed.
  ///
  /// In en, this message translates to:
  /// **'Could not download the update. Check your connection and try again.'**
  String get updateFailed;

  /// No description provided for @updateAvailable.
  ///
  /// In en, this message translates to:
  /// **'Update available'**
  String get updateAvailable;

  /// No description provided for @updateTo.
  ///
  /// In en, this message translates to:
  /// **'Update to {version}'**
  String updateTo(String version);

  /// No description provided for @appUpdate.
  ///
  /// In en, this message translates to:
  /// **'App update'**
  String get appUpdate;

  /// No description provided for @checkingForUpdate.
  ///
  /// In en, this message translates to:
  /// **'Checking for updates…'**
  String get checkingForUpdate;

  /// No description provided for @upToDate.
  ///
  /// In en, this message translates to:
  /// **'You have the latest version'**
  String get upToDate;

  /// No description provided for @ourShops.
  ///
  /// In en, this message translates to:
  /// **'Our shops'**
  String get ourShops;

  /// No description provided for @findShops.
  ///
  /// In en, this message translates to:
  /// **'Find a shop near you'**
  String get findShops;

  /// No description provided for @nearMe.
  ///
  /// In en, this message translates to:
  /// **'Near me'**
  String get nearMe;

  /// No description provided for @shopsNearestFirst.
  ///
  /// In en, this message translates to:
  /// **'{count} shops · nearest first'**
  String shopsNearestFirst(String count);

  /// No description provided for @shopsCount.
  ///
  /// In en, this message translates to:
  /// **'{count} shops'**
  String shopsCount(String count);

  /// No description provided for @shoppingHere.
  ///
  /// In en, this message translates to:
  /// **'You\'re shopping here'**
  String get shoppingHere;

  /// No description provided for @shopHere.
  ///
  /// In en, this message translates to:
  /// **'Shop here'**
  String get shopHere;

  /// No description provided for @directions.
  ///
  /// In en, this message translates to:
  /// **'Directions'**
  String get directions;

  /// No description provided for @locationNotSet.
  ///
  /// In en, this message translates to:
  /// **'Location not set yet'**
  String get locationNotSet;

  /// No description provided for @kmAway.
  ///
  /// In en, this message translates to:
  /// **'{distance} km away'**
  String kmAway(String distance);

  /// No description provided for @metersAway.
  ///
  /// In en, this message translates to:
  /// **'{distance} m away'**
  String metersAway(String distance);

  /// No description provided for @locationBlocked.
  ///
  /// In en, this message translates to:
  /// **'Location is off - showing all shops'**
  String get locationBlocked;

  /// No description provided for @findingYou.
  ///
  /// In en, this message translates to:
  /// **'Finding you…'**
  String get findingYou;

  /// No description provided for @setLocationOnMap.
  ///
  /// In en, this message translates to:
  /// **'Set location on map'**
  String get setLocationOnMap;

  /// No description provided for @onTheMap.
  ///
  /// In en, this message translates to:
  /// **'On the map'**
  String get onTheMap;

  /// No description provided for @moveMapHint.
  ///
  /// In en, this message translates to:
  /// **'Move the map to put the pin on your shop'**
  String get moveMapHint;

  /// No description provided for @imAtTheShop.
  ///
  /// In en, this message translates to:
  /// **'I\'m at the shop'**
  String get imAtTheShop;

  /// No description provided for @saveLocation.
  ///
  /// In en, this message translates to:
  /// **'Save location'**
  String get saveLocation;

  /// No description provided for @locationSaved.
  ///
  /// In en, this message translates to:
  /// **'Shop location saved'**
  String get locationSaved;

  /// No description provided for @scanInBox.
  ///
  /// In en, this message translates to:
  /// **'Fit the barcode inside the box'**
  String get scanInBox;

  /// No description provided for @scanHolding.
  ///
  /// In en, this message translates to:
  /// **'Hold steady…'**
  String get scanHolding;

  /// No description provided for @checkTheNumber.
  ///
  /// In en, this message translates to:
  /// **'The last digit does not match this barcode - check the number. Press again to use it as typed.'**
  String get checkTheNumber;

  /// No description provided for @typeToSearch.
  ///
  /// In en, this message translates to:
  /// **'Type to search'**
  String get typeToSearch;

  /// No description provided for @nothingMatches.
  ///
  /// In en, this message translates to:
  /// **'Nothing matches'**
  String get nothingMatches;

  /// No description provided for @askTheShop.
  ///
  /// In en, this message translates to:
  /// **'Can\'t find an item? Ask the shop'**
  String get askTheShop;

  /// No description provided for @askTheShopHint.
  ///
  /// In en, this message translates to:
  /// **'They\'ll try to get it for you.'**
  String get askTheShopHint;

  /// No description provided for @askItemName.
  ///
  /// In en, this message translates to:
  /// **'What do you need?'**
  String get askItemName;

  /// No description provided for @askAnother.
  ///
  /// In en, this message translates to:
  /// **'Ask for another'**
  String get askAnother;

  /// No description provided for @youAskedFor.
  ///
  /// In en, this message translates to:
  /// **'You asked for'**
  String get youAskedFor;

  /// No description provided for @customerAskedFor.
  ///
  /// In en, this message translates to:
  /// **'The customer asked for'**
  String get customerAskedFor;

  /// No description provided for @requestWaiting.
  ///
  /// In en, this message translates to:
  /// **'Waiting for the shop'**
  String get requestWaiting;

  /// No description provided for @requestAdded.
  ///
  /// In en, this message translates to:
  /// **'Added'**
  String get requestAdded;

  /// No description provided for @notAvailable.
  ///
  /// In en, this message translates to:
  /// **'Not available'**
  String get notAvailable;

  /// No description provided for @addToOrder.
  ///
  /// In en, this message translates to:
  /// **'Add to order'**
  String get addToOrder;

  /// No description provided for @pickTheItem.
  ///
  /// In en, this message translates to:
  /// **'Pick the item'**
  String get pickTheItem;

  /// No description provided for @priceEach.
  ///
  /// In en, this message translates to:
  /// **'Price each'**
  String get priceEach;

  /// No description provided for @changeItems.
  ///
  /// In en, this message translates to:
  /// **'Change items'**
  String get changeItems;

  /// No description provided for @changeItemsHint.
  ///
  /// In en, this message translates to:
  /// **'Add what you forgot or change the amounts. You can do this until the shop accepts the order.'**
  String get changeItemsHint;

  /// No description provided for @saveChanges.
  ///
  /// In en, this message translates to:
  /// **'Save changes'**
  String get saveChanges;

  /// No description provided for @reopenOrder.
  ///
  /// In en, this message translates to:
  /// **'Re-open order'**
  String get reopenOrder;

  /// No description provided for @orderReopened.
  ///
  /// In en, this message translates to:
  /// **'Order re-opened'**
  String get orderReopened;

  /// No description provided for @orderAgain.
  ///
  /// In en, this message translates to:
  /// **'Order again'**
  String get orderAgain;

  /// No description provided for @orderAgainAdded.
  ///
  /// In en, this message translates to:
  /// **'Added to your cart'**
  String get orderAgainAdded;

  /// No description provided for @orderAgainSkipped.
  ///
  /// In en, this message translates to:
  /// **'{count} item(s) are not available now'**
  String orderAgainSkipped(String count);

  /// No description provided for @newSale.
  ///
  /// In en, this message translates to:
  /// **'New sale'**
  String get newSale;

  /// No description provided for @scanOrSearch.
  ///
  /// In en, this message translates to:
  /// **'Scan or search an item'**
  String get scanOrSearch;

  /// No description provided for @saleEmpty.
  ///
  /// In en, this message translates to:
  /// **'Scan a barcode or search to add the first item'**
  String get saleEmpty;

  /// No description provided for @walkInCustomer.
  ///
  /// In en, this message translates to:
  /// **'Walk-in customer'**
  String get walkInCustomer;

  /// No description provided for @changeCustomer.
  ///
  /// In en, this message translates to:
  /// **'Change'**
  String get changeCustomer;

  /// No description provided for @findCustomer.
  ///
  /// In en, this message translates to:
  /// **'Mobile number or name'**
  String get findCustomer;

  /// No description provided for @orTypeNameAndMobile.
  ///
  /// In en, this message translates to:
  /// **'Or type the name and mobile for the invoice'**
  String get orTypeNameAndMobile;

  /// No description provided for @customerNameLabel.
  ///
  /// In en, this message translates to:
  /// **'Name'**
  String get customerNameLabel;

  /// No description provided for @mobileNumber.
  ///
  /// In en, this message translates to:
  /// **'Mobile number'**
  String get mobileNumber;

  /// No description provided for @useTheseDetails.
  ///
  /// In en, this message translates to:
  /// **'Use these details'**
  String get useTheseDetails;

  /// No description provided for @noNameNeeded.
  ///
  /// In en, this message translates to:
  /// **'Walk-in, no name'**
  String get noNameNeeded;

  /// No description provided for @completeSale.
  ///
  /// In en, this message translates to:
  /// **'Complete sale · {amount}'**
  String completeSale(String amount);

  /// No description provided for @saleDone.
  ///
  /// In en, this message translates to:
  /// **'Sale {number} done'**
  String saleDone(String number);

  /// No description provided for @saleDoneHint.
  ///
  /// In en, this message translates to:
  /// **'Paid in cash. Print or share the invoice.'**
  String get saleDoneHint;

  /// No description provided for @nextSale.
  ///
  /// In en, this message translates to:
  /// **'Next sale'**
  String get nextSale;

  /// No description provided for @noItemWithBarcode.
  ///
  /// In en, this message translates to:
  /// **'No item with this barcode'**
  String get noItemWithBarcode;

  /// No description provided for @counterSale.
  ///
  /// In en, this message translates to:
  /// **'Counter sale'**
  String get counterSale;

  /// No description provided for @paidInCash.
  ///
  /// In en, this message translates to:
  /// **'Paid in cash'**
  String get paidInCash;

  /// No description provided for @clearSaleQuestion.
  ///
  /// In en, this message translates to:
  /// **'Clear this sale?'**
  String get clearSaleQuestion;

  /// No description provided for @clearSale.
  ///
  /// In en, this message translates to:
  /// **'Clear'**
  String get clearSale;

  /// No description provided for @orderChangedByCustomer.
  ///
  /// In en, this message translates to:
  /// **'The customer changed this order'**
  String get orderChangedByCustomer;

  /// No description provided for @checkingSources.
  ///
  /// In en, this message translates to:
  /// **'Checking with every source…'**
  String get checkingSources;

  /// No description provided for @checkFixFirst.
  ///
  /// In en, this message translates to:
  /// **'Fix before saving'**
  String get checkFixFirst;

  /// No description provided for @checkPleaseLook.
  ///
  /// In en, this message translates to:
  /// **'Please check'**
  String get checkPleaseLook;

  /// No description provided for @checkLooksRight.
  ///
  /// In en, this message translates to:
  /// **'Looks right'**
  String get checkLooksRight;

  /// No description provided for @checkVerified.
  ///
  /// In en, this message translates to:
  /// **'{count, plural, =1{Matches 1 source} other{Matches {count} sources}}'**
  String checkVerified(int count);

  /// No description provided for @checkUnknownTitle.
  ///
  /// In en, this message translates to:
  /// **'Nobody knows this barcode yet'**
  String get checkUnknownTitle;

  /// No description provided for @checkOrigin.
  ///
  /// In en, this message translates to:
  /// **'Barcode registered in {country}'**
  String checkOrigin(String country);

  /// No description provided for @checkRecheck.
  ///
  /// In en, this message translates to:
  /// **'Check again'**
  String get checkRecheck;

  /// No description provided for @useThis.
  ///
  /// In en, this message translates to:
  /// **'Use'**
  String get useThis;

  /// No description provided for @checkBarcodeInvalid.
  ///
  /// In en, this message translates to:
  /// **'The barcode\'s last digit doesn\'t fit - scan it again or check the number.'**
  String get checkBarcodeInvalid;

  /// No description provided for @checkBarcodeStoreOnly.
  ///
  /// In en, this message translates to:
  /// **'A code the shop printed itself - no other source knows it.'**
  String get checkBarcodeStoreOnly;

  /// No description provided for @checkBarcodeDuplicate.
  ///
  /// In en, this message translates to:
  /// **'This barcode is already on {item}.'**
  String checkBarcodeDuplicate(String item);

  /// No description provided for @checkUnknown.
  ///
  /// In en, this message translates to:
  /// **'No list or product database knows this barcode - check the details by hand.'**
  String get checkUnknown;

  /// No description provided for @checkSourcesDisagree.
  ///
  /// In en, this message translates to:
  /// **'The sources disagree - it is also called \"{names}\".'**
  String checkSourcesDisagree(String names);

  /// No description provided for @checkReferenceDoubtful.
  ///
  /// In en, this message translates to:
  /// **'The reference list calls it \"{name}\", but the other sources disagree.'**
  String checkReferenceDoubtful(String name);

  /// No description provided for @checkSizeConflict.
  ///
  /// In en, this message translates to:
  /// **'The sources give different sizes: {sizes}.'**
  String checkSizeConflict(String sizes);

  /// No description provided for @checkNameMismatch.
  ///
  /// In en, this message translates to:
  /// **'This barcode belongs to \"{name}\".'**
  String checkNameMismatch(String name);

  /// No description provided for @checkSizeMismatch.
  ///
  /// In en, this message translates to:
  /// **'The size looks wrong ({current}). The pack is \"{name}\".'**
  String checkSizeMismatch(String current, String name);

  /// No description provided for @checkSizeMissing.
  ///
  /// In en, this message translates to:
  /// **'Add the pack size: \"{name}\".'**
  String checkSizeMissing(String name);

  /// No description provided for @checkBrandMissing.
  ///
  /// In en, this message translates to:
  /// **'Brand: {brand}.'**
  String checkBrandMissing(String brand);

  /// No description provided for @checkBrandHint.
  ///
  /// In en, this message translates to:
  /// **'The maker is {brand} - add it as a brand to use it.'**
  String checkBrandHint(String brand);

  /// No description provided for @checkBrandMismatch.
  ///
  /// In en, this message translates to:
  /// **'The brand looks like {brand}, not {current}.'**
  String checkBrandMismatch(String brand, String current);

  /// No description provided for @checkPictureMissing.
  ///
  /// In en, this message translates to:
  /// **'A picture of this pack is available.'**
  String get checkPictureMissing;

  /// No description provided for @checkWhatSourcesSay.
  ///
  /// In en, this message translates to:
  /// **'What each source says ({count})'**
  String checkWhatSourcesSay(int count);

  /// No description provided for @sourceReference.
  ///
  /// In en, this message translates to:
  /// **'Reference list'**
  String get sourceReference;

  /// No description provided for @sourceShops.
  ///
  /// In en, this message translates to:
  /// **'Other Dokan shops'**
  String get sourceShops;

  /// No description provided for @draftFromSource.
  ///
  /// In en, this message translates to:
  /// **'Filled in from {source} - check before saving'**
  String draftFromSource(String source);

  /// No description provided for @updateCheckFailed.
  ///
  /// In en, this message translates to:
  /// **'Couldn\'t check - no internet?'**
  String get updateCheckFailed;

  /// No description provided for @showMore.
  ///
  /// In en, this message translates to:
  /// **'more'**
  String get showMore;

  /// No description provided for @showLess.
  ///
  /// In en, this message translates to:
  /// **'less'**
  String get showLess;

  /// No description provided for @cashReceived.
  ///
  /// In en, this message translates to:
  /// **'Cash received'**
  String get cashReceived;

  /// No description provided for @changeToReturn.
  ///
  /// In en, this message translates to:
  /// **'Change to give'**
  String get changeToReturn;

  /// No description provided for @shortBy.
  ///
  /// In en, this message translates to:
  /// **'Still due'**
  String get shortBy;

  /// No description provided for @priceForThisSale.
  ///
  /// In en, this message translates to:
  /// **'Price for this sale'**
  String get priceForThisSale;

  /// No description provided for @saleNote.
  ///
  /// In en, this message translates to:
  /// **'Note on the invoice (optional)'**
  String get saleNote;

  /// No description provided for @requestsWaiting.
  ///
  /// In en, this message translates to:
  /// **'{count} waiting'**
  String requestsWaiting(int count);

  /// No description provided for @requestsClosed.
  ///
  /// In en, this message translates to:
  /// **'This order can no longer be changed.'**
  String get requestsClosed;

  /// No description provided for @requestNeedsAnswer.
  ///
  /// In en, this message translates to:
  /// **'Add it, or mark not available'**
  String get requestNeedsAnswer;
}

class _AppLocalizationsDelegate
    extends LocalizationsDelegate<AppLocalizations> {
  const _AppLocalizationsDelegate();

  @override
  Future<AppLocalizations> load(Locale locale) {
    return SynchronousFuture<AppLocalizations>(lookupAppLocalizations(locale));
  }

  @override
  bool isSupported(Locale locale) =>
      <String>['bn', 'en'].contains(locale.languageCode);

  @override
  bool shouldReload(_AppLocalizationsDelegate old) => false;
}

AppLocalizations lookupAppLocalizations(Locale locale) {
  // Lookup logic when only language code is specified.
  switch (locale.languageCode) {
    case 'bn':
      return AppLocalizationsBn();
    case 'en':
      return AppLocalizationsEn();
  }

  throw FlutterError(
    'AppLocalizations.delegate failed to load unsupported locale "$locale". This is likely '
    'an issue with the localizations generation tool. Please file an issue '
    'on GitHub with a reproducible sample app and the gen-l10n configuration '
    'that was used.',
  );
}
