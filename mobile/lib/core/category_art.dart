import 'package:flutter/material.dart';

import '../features/shop_widgets.dart';
import '../models/catalog.dart';
import 'theme.dart';

/// A category's picture when the shop has uploaded one; otherwise a line icon in the app's own
/// colours - the same drawing on every phone, no emoji cartoons.
class CategoryAvatar extends StatelessWidget {
  const CategoryAvatar({super.key, required this.category, this.size = 32, this.filled = false});

  final Category category;
  final double size;

  final bool filled;

  @override
  Widget build(BuildContext context) {
    final url = category.imageUrl;
    if (url != null && url.isNotEmpty) {
      return ClipOval(child: SizedBox(width: size, height: size, child: ProductImage(url: url)));
    }

    return Container(
      width: size,
      height: size,
      alignment: Alignment.center,
      decoration: BoxDecoration(shape: BoxShape.circle, color: filled ? AppColors.lime : AppColors.limeSoft),
      child: Icon(categoryIcon(category), color: AppColors.forest, size: size * 0.55),
    );
  }
}

IconData categoryIcon(Category category) {
  final slug = category.slug;
  if (slug != null && _bySlug.containsKey(slug)) return _bySlug[slug]!;

  final name = category.name.toLowerCase();
  for (final entry in _byWord.entries) {
    if (name.contains(entry.key)) return entry.value;
  }

  return Icons.category_outlined;
}

const _bySlug = <String, IconData>{
  'rice-dal-grains': Icons.rice_bowl_outlined,
  'rice': Icons.rice_bowl_outlined,
  'dal': Icons.grain_outlined,
  'flour-suji': Icons.grain_outlined,
  'muri-chira': Icons.breakfast_dining_outlined,
  'cooking-essentials': Icons.soup_kitchen_outlined,
  'cooking-oil': Icons.water_drop_outlined,
  'ghee-butter': Icons.breakfast_dining_outlined,
  'spices': Icons.local_fire_department_outlined,
  'sugar-salt': Icons.grain_outlined,
  'sauce-pickle': Icons.liquor_outlined,
  'noodles-pasta': Icons.ramen_dining_outlined,
  'semai-dessert-mix': Icons.cake_outlined,
  'fresh-produce': Icons.eco_outlined,
  'vegetables': Icons.eco_outlined,
  'leafy-greens': Icons.grass_outlined,
  'onion-garlic-ginger': Icons.spa_outlined,
  'potato': Icons.egg_alt_outlined,
  'fruits': Icons.apple,
  'fish-meat-eggs': Icons.set_meal_outlined,
  'fish': Icons.set_meal_outlined,
  'dried-fish': Icons.set_meal_outlined,
  'chicken': Icons.kebab_dining_outlined,
  'beef-mutton': Icons.kebab_dining_outlined,
  'eggs': Icons.egg_outlined,
  'dairy': Icons.local_drink_outlined,
  'milk': Icons.local_drink_outlined,
  'milk-powder': Icons.local_drink_outlined,
  'condensed-milk': Icons.local_drink_outlined,
  'yogurt-cheese': Icons.icecream_outlined,
  'ice-cream': Icons.icecream_outlined,
  'bakery-snacks': Icons.bakery_dining_outlined,
  'biscuits': Icons.cookie_outlined,
  'bread-cake': Icons.bakery_dining_outlined,
  'chips-chanachur': Icons.fastfood_outlined,
  'chocolate-candy': Icons.cake_outlined,
  'nuts-dry-fruits': Icons.spa_outlined,
  'beverages': Icons.local_cafe_outlined,
  'tea-coffee': Icons.emoji_food_beverage_outlined,
  'soft-drinks': Icons.local_drink_outlined,
  'juice-drinks': Icons.local_bar_outlined,
  'drinking-water': Icons.water_drop_outlined,
  'health-drinks': Icons.local_cafe_outlined,
  'frozen-ready-food': Icons.ac_unit_outlined,
  'frozen-snacks': Icons.ac_unit_outlined,
  'frozen-fish-meat': Icons.ac_unit_outlined,
  'ready-mix': Icons.soup_kitchen_outlined,
  'health-wellness': Icons.favorite_outline,
  'honey': Icons.water_drop_outlined,
  'dates': Icons.spa_outlined,
  'saline-first-aid': Icons.medical_services_outlined,
  'baby-care': Icons.child_care_outlined,
  'baby-food': Icons.child_care_outlined,
  'diapers-wipes': Icons.child_friendly_outlined,
  'baby-toiletries': Icons.child_care_outlined,
  'personal-care': Icons.spa_outlined,
  'soap-body-wash': Icons.soap_outlined,
  'shampoo-hair-care': Icons.face_retouching_natural_outlined,
  'oral-care': Icons.brush_outlined,
  'skin-care-cosmetics': Icons.face_outlined,
  'shaving-grooming': Icons.content_cut_outlined,
  'feminine-hygiene': Icons.favorite_outline,
  'household-cleaning': Icons.cleaning_services_outlined,
  'detergent-laundry': Icons.local_laundry_service_outlined,
  'dishwashing': Icons.wash_outlined,
  'floor-toilet-cleaner': Icons.cleaning_services_outlined,
  'pest-control': Icons.pest_control_outlined,
  'tissue-paper': Icons.receipt_long_outlined,
  'kitchen-supplies': Icons.kitchen_outlined,
  'batteries-stationery': Icons.battery_charging_full_outlined,
  'pan-tobacco': Icons.smoking_rooms_outlined,
  'cigarettes': Icons.smoking_rooms_outlined,
  'pan-supari': Icons.eco_outlined,
};

const _byWord = <String, IconData>{
  'rice': Icons.rice_bowl_outlined,
  'dal': Icons.grain_outlined,
  'lentil': Icons.grain_outlined,
  'flour': Icons.grain_outlined,
  'atta': Icons.grain_outlined,
  'oil': Icons.water_drop_outlined,
  'ghee': Icons.breakfast_dining_outlined,
  'butter': Icons.breakfast_dining_outlined,
  'spice': Icons.local_fire_department_outlined,
  'masala': Icons.local_fire_department_outlined,
  'salt': Icons.grain_outlined,
  'sugar': Icons.grain_outlined,
  'noodle': Icons.ramen_dining_outlined,
  'pasta': Icons.ramen_dining_outlined,
  'vegetable': Icons.eco_outlined,
  'fruit': Icons.apple,
  'fish': Icons.set_meal_outlined,
  'chicken': Icons.kebab_dining_outlined,
  'meat': Icons.kebab_dining_outlined,
  'beef': Icons.kebab_dining_outlined,
  'mutton': Icons.kebab_dining_outlined,
  'egg': Icons.egg_outlined,
  'milk': Icons.local_drink_outlined,
  'dairy': Icons.local_drink_outlined,
  'cheese': Icons.icecream_outlined,
  'yogurt': Icons.icecream_outlined,
  'ice cream': Icons.icecream_outlined,
  'biscuit': Icons.cookie_outlined,
  'cookie': Icons.cookie_outlined,
  'bread': Icons.bakery_dining_outlined,
  'cake': Icons.cake_outlined,
  'bakery': Icons.bakery_dining_outlined,
  'snack': Icons.fastfood_outlined,
  'chips': Icons.fastfood_outlined,
  'chocolate': Icons.cake_outlined,
  'candy': Icons.cake_outlined,
  'nut': Icons.spa_outlined,
  'tea': Icons.emoji_food_beverage_outlined,
  'coffee': Icons.coffee_outlined,
  'drink': Icons.local_drink_outlined,
  'beverage': Icons.local_cafe_outlined,
  'juice': Icons.local_bar_outlined,
  'water': Icons.water_drop_outlined,
  'frozen': Icons.ac_unit_outlined,
  'honey': Icons.water_drop_outlined,
  'date': Icons.spa_outlined,
  'medicine': Icons.medication_outlined,
  'health': Icons.favorite_outline,
  'baby': Icons.child_care_outlined,
  'diaper': Icons.child_friendly_outlined,
  'soap': Icons.soap_outlined,
  'shampoo': Icons.face_retouching_natural_outlined,
  'tooth': Icons.brush_outlined,
  'cosmetic': Icons.face_outlined,
  'skin': Icons.face_outlined,
  'shav': Icons.content_cut_outlined,
  'personal': Icons.spa_outlined,
  'detergent': Icons.local_laundry_service_outlined,
  'laundry': Icons.local_laundry_service_outlined,
  'dish': Icons.wash_outlined,
  'clean': Icons.cleaning_services_outlined,
  'household': Icons.cleaning_services_outlined,
  'tissue': Icons.receipt_long_outlined,
  'kitchen': Icons.kitchen_outlined,
  'batter': Icons.battery_charging_full_outlined,
  'stationery': Icons.edit_outlined,
  'tobacco': Icons.smoking_rooms_outlined,
  'cigarette': Icons.smoking_rooms_outlined,
  'pan': Icons.eco_outlined,
  'pet': Icons.pets_outlined,
  'electronic': Icons.devices_outlined,
  'cloth': Icons.checkroom_outlined,
  'toy': Icons.toys_outlined,
};
